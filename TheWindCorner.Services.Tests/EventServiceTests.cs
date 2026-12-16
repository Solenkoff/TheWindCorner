namespace TheWindCorner.Services.Tests
{
    using Microsoft.AspNetCore.Identity;
    using NUnit.Framework;
    using MockQueryable;
    using Moq;

    using TheWindCorner.Data.Models.User;
    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Repositories.Interfaces;
    using TheWindCorner.Services.Core;
    using TheWindCorner.Services.Core.Data.Event.Enums;
    using TheWindCorner.Services.Core.Data.Event.Request;
    using TheWindCorner.Services.Core.Data.Shared.Contracts;
    using TheWindCorner.Services.Core.Data.Shared.Enums;
    using TheWindCorner.Services.Core.Data.Shared.Request;

    using static TheWindCorner.Common.RoleConstants;


    [TestFixture]
    public class EventServiceTests
    {
        private Mock<IRepository<Event, Guid>> events = null!;
        private Mock<IRepository<Image, Guid>> images = null!;
        private Mock<UserManager<ApplicationUser>> users = null!;
        private Mock<IImageStorageService> storage = null!;
        private EventService service = null!;
        private ApplicationUser admin = null!;
        private Event windEvent = null!;
        private List<Event> eventData = null!;
        private List<Image> imageData = null!;
        private DateTime now;

        [SetUp]
        public void SetUp()
        {
            now = DateTime.UtcNow;
            admin = new ApplicationUser { UserName = "admin" };
            windEvent = new Event { Title = "Wind festival", ShortDescription = "A wind sports festival.",
                FullDescription = "A full description of the festival.", Location = "Varna",
                Start = now.AddDays(2), End = now.AddDays(3), CreatedById = admin.Id, CreatedBy = admin };

            eventData = new() { windEvent };
            imageData = new();
            events = Repository<Event>(eventData);
            images = Repository<Image>(imageData);
            users = new Mock<UserManager<ApplicationUser>>(Mock.Of<IUserStore<ApplicationUser>>(),
                null, null, null, null, null, null, null, null);

            users.Setup(u => u.FindByIdAsync(admin.Id.ToString())).ReturnsAsync(admin);
            users.Setup(u => u.IsInRoleAsync(admin, AdminRoleName)).ReturnsAsync(true);
            storage = new Mock<IImageStorageService>();
            storage.Setup(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), ImageStorageFolder.Event)).ReturnsAsync("/uploads/new.jpg");

            storage.Setup(s => s.DeleteAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
            service = new EventService(events.Object, images.Object, users.Object, storage.Object);
        }

        private static Mock<IRepository<T, Guid>> Repository<T>(List<T> data) where T : class
        {
            var mock = new Mock<IRepository<T, Guid>>();

            mock.Setup(r => r.All()).Returns(() => data.BuildMock());
            mock.Setup(r => r.AllAsNoTracking()).Returns(() => data.BuildMock());
            mock.Setup(r => r.AddAsync(It.IsAny<T>())).Returns(Task.CompletedTask);
            mock.Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<T>>())).Returns(Task.CompletedTask);
            mock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(1);

            return mock;
        }

        private SaveEventRequestModel Request(bool edit = false) => new()
        {
            Id = edit ? windEvent.Id : null, UserId = admin.Id, Title = "Updated festival",
            ShortDescription = "A new wind sports festival.", FullDescription = "A full description of the new festival.",
            Location = "Burgas", Start = now.AddDays(4), End = now.AddDays(5)
        };

        private static ImageUploadRequestModel Photo() => new()
        {
            FileName = "photo.jpg", Length = 3, Content = new MemoryStream(new byte[] { 255, 216, 255 })
        };

        private Image ExistingPhoto(int order = 0) => new()
        {
            EntityId = windEvent.Id, EntityType = ImageEntityType.Event, DisplayOrder = order, Path = $"/uploads/old{order}.jpg"
        };


        [Test]
        public async Task CreateEvent_InvalidTitle_RejectsRequest()
        {
            var request = Request(false);
            request.Title = "";
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidRequest));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateEvent_UnknownUser_Forbidden()
        {
            var request = Request(false);
            request.UserId = Guid.NewGuid();
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.Forbidden));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateEvent_DeletedUser_Forbidden()
        {
            var request = Request(false);
            admin.IsDeleted = true;
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.Forbidden));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateEvent_RegularUser_Forbidden()
        {
            var request = Request(false);
            users.Setup(u => u.IsInRoleAsync(admin, AdminRoleName)).ReturnsAsync(false);
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.Forbidden));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateEvent_EndBeforeStart_InvalidDates()
        {
            var request = Request(false);
            request.End = request.Start.AddDays(-1);
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidDates));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateEvent_NonUtcStart_InvalidDates()
        {
            var request = Request(false);
            request.Start = DateTime.SpecifyKind(request.Start, DateTimeKind.Unspecified);
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidDates));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateEvent_NonUtcEnd_InvalidDates()
        {
            var request = Request(false);
            request.End = DateTime.SpecifyKind(request.End, DateTimeKind.Unspecified);
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidDates));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateEvent_DefaultStart_InvalidDates()
        {
            var request = Request(false);
            request.Start = default;
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidDates));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateEvent_InvalidImage_RejectsRequest()
        {
            var request = Request(false);
            var photo = Photo();
            photo.FileName = "photo.exe";
            request.Images.Add(photo);
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidImage));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateEvent_PartialUploadFailure_CleansUp()
        {
            var request = Request(false);
            request.Images.AddRange(new[] { Photo(), Photo() });
            storage.SetupSequence(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), ImageStorageFolder.Event)).ReturnsAsync("/uploads/first.jpg").ThrowsAsync(new IOException());
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.ImageUploadFailed));
            storage.Verify(s => s.DeleteAsync("/uploads/first.jpg"), Times.Once);
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateEvent_PersistenceFailure_CleansUp()
        {
            var request = Request(false);
            request.Images.Add(Photo());
            events.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.PersistenceFailed));
            storage.Verify(s => s.DeleteAsync("/uploads/new.jpg"), Times.Once);
        }

        [Test]
        public async Task EditEvent_InvalidTitle_RejectsRequest()
        {
            var request = Request(true);
            request.Title = "";
            var result = await service.EditEventAsync(request);
            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidRequest));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_UnknownUser_Forbidden()
        {
            var request = Request(true);
            request.UserId = Guid.NewGuid();
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.Forbidden));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_DeletedUser_Forbidden()
        {
            var request = Request(true);
            admin.IsDeleted = true;
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.Forbidden));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_RegularUser_Forbidden()
        {
            var request = Request(true);
            users.Setup(u => u.IsInRoleAsync(admin, AdminRoleName)).ReturnsAsync(false);
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.Forbidden));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_EndBeforeStart_InvalidDates()
        {
            var request = Request(true);
            request.End = request.Start.AddDays(-1);
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidDates));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_NonUtcStart_InvalidDates()
        {
            var request = Request(true);
            request.Start = DateTime.SpecifyKind(request.Start, DateTimeKind.Unspecified);
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidDates));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_NonUtcEnd_InvalidDates()
        {
            var request = Request(true);
            request.End = DateTime.SpecifyKind(request.End, DateTimeKind.Unspecified);
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidDates));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_DefaultStart_InvalidDates()
        {
            var request = Request(true);
            request.Start = default;
            var result = await service.EditEventAsync(request);
            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidDates));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_InvalidImage_RejectsRequest()
        {
            var request = Request(true);
            var photo = Photo();
            photo.FileName = "photo.exe";
            request.Images.Add(photo);
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidImage));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_PartialUploadFailure_CleansUp()
        {
            var request = Request(true);
            request.Images.AddRange(new[] { Photo(), Photo() });
            request.ImageOrder.AddRange(new[] { "new:0", "new:1" });
            storage.SetupSequence(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), ImageStorageFolder.Event)).ReturnsAsync("/uploads/first.jpg").ThrowsAsync(new IOException());

            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.ImageUploadFailed));
            storage.Verify(s => s.DeleteAsync("/uploads/first.jpg"), Times.Once);
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_PersistenceFailure_CleansUp()
        {
            var request = Request(true);
            request.Images.Add(Photo());
            request.ImageOrder.Add("new:0");
            events.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.PersistenceFailed));
            storage.Verify(s => s.DeleteAsync("/uploads/new.jpg"), Times.Once);
        }

        [Test]
        public async Task CreateEvent_Admin_CreatesEventWithImage()
        {
            var request = Request(false);
            request.Images.Add(Photo());
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.Success));
            Assert.That(result.EventId, Is.Not.Null);
            events.Verify(r => r.AddAsync(It.Is<Event>(e => e.Title == request.Title && e.CreatedById == admin.Id && e.Status == EventStatus.Upcoming)), Times.Once);
            images.Verify(r => r.AddRangeAsync(It.Is<IEnumerable<Image>>(list => list.Count() == 1 && list.All(i => i.EntityId == result.EventId && i.EntityType == ImageEntityType.Event && i.DisplayOrder == 0))), Times.Once);
            events.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task CreateEvent_Moderator_CanCreate()
        {
            var request = Request(false);
            users.Setup(u => u.IsInRoleAsync(admin, AdminRoleName)).ReturnsAsync(false);
            users.Setup(u => u.IsInRoleAsync(admin, ModeratorRoleName)).ReturnsAsync(true);
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.Success));
        }

        [Test]
        public async Task CreateEvent_Ongoing_SetsStatus()
        {
            var request = Request(false);
            request.Start = now.AddDays(-1);
            request.End = now.AddDays(1);
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.Success));
            events.Verify(r => r.AddAsync(It.Is<Event>(e => e.Status == EventStatus.Ongoing)), Times.Once);
        }

        [Test]
        public async Task CreateEvent_Finished_SetsStatus()
        {
            var request = Request(false);
            request.Start = now.AddDays(-3);
            request.End = now.AddDays(-2);
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.Success));
            events.Verify(r => r.AddAsync(It.Is<Event>(e => e.Status == EventStatus.Finished)), Times.Once);
        }

        [Test]
        public async Task CreateEvent_CleanupFailure_PreservesStatus()
        {
            var request = Request(false);
            request.Images.Add(Photo());
            events.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());
            storage.Setup(s => s.DeleteAsync(It.IsAny<string>())).ThrowsAsync(new IOException());
            var result = await service.CreateEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.PersistenceFailed));
            storage.Verify(s => s.DeleteAsync("/uploads/new.jpg"), Times.Once);
        }

        [Test]
        public async Task EditEvent_MissingId_InvalidRequest()
        {
            var request = Request(true);
            request.Id = null;
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidRequest));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_EmptyId_InvalidRequest()
        {
            var request = Request(true);
            request.Id = Guid.Empty;
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidRequest));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_MissingEvent_NotFound()
        {
            var request = Request(true);
            request.Id = Guid.NewGuid();
            var result = await service.EditEventAsync(request);
            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.EventNotFound));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_NullExistingIds_InvalidImage()
        {
            var request = Request(true);
            request.ExistingImageIds = null!;
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidImage));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_NullOrder_InvalidImage()
        {
            var request = Request(true);
            request.ImageOrder = null!;
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidImage));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_TooManyCombinedImages_InvalidImage()
        {
            var request = Request(true);
            var old = ExistingPhoto();
            imageData.Add(old);
            request.ExistingImageIds.Add(old.Id);
            for (int i = 0; i < 5; i++) request.Images.Add(Photo());
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidImage));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_DuplicateIds_InvalidImage()
        {
            var request = Request(true);
            var old = ExistingPhoto();
            imageData.Add(old);
            request.ExistingImageIds.AddRange(new[] { old.Id, old.Id });
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidImage));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_ForeignId_InvalidImage()
        {
            var request = Request(true);
            request.ExistingImageIds.Add(Guid.NewGuid());
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidImage));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_MissingOrder_InvalidImage()
        {
            var request = Request(true);
            request.Images.Add(Photo());
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidImage));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_WrongOrder_InvalidImage()
        {
            var request = Request(true);
            request.Images.Add(Photo());
            request.ImageOrder.Add("new:1");
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.InvalidImage));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditEvent_UpdatesFieldsAndImages()
        {
            var request = Request(true);
            var keep = ExistingPhoto();
            var remove = ExistingPhoto(1);

            imageData.AddRange(new[] { keep, remove });
            request.ExistingImageIds.Add(keep.Id);
            request.Images.Add(Photo());
            request.ImageOrder.AddRange(new[] { "new:0", $"existing:{keep.Id}" });
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.Success));
            Assert.That(windEvent.Title, Is.EqualTo(request.Title));
            Assert.That(windEvent.Location, Is.EqualTo(request.Location));
            Assert.That(windEvent.Start, Is.EqualTo(request.Start));
            Assert.That(keep.DisplayOrder, Is.EqualTo(1));
            images.Verify(r => r.Delete(remove), Times.Once);
            images.Verify(r => r.AddAsync(It.Is<Image>(i => i.EntityId == windEvent.Id && i.DisplayOrder == 0)), Times.Once);
            storage.Verify(s => s.DeleteAsync(remove.Path), Times.Once);
            events.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task EditEvent_CancelledEvent_RemainsCancelled()
        {
            var request = Request(true);
            windEvent.Status = EventStatus.Cancelled;
            var result = await service.EditEventAsync(request);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.Success));
            Assert.That(windEvent.Status, Is.EqualTo(EventStatus.Cancelled));
        }

        [Test]
        public async Task DeleteEvent_UnknownUser_Forbidden()
        {
            var result = await service.DeleteEventAsync(windEvent.Id, Guid.NewGuid());
            Assert.That(result, Is.EqualTo(EventServiceStatus.Forbidden));
        }

        [Test]
        public async Task DeleteEvent_MissingEvent_NotFound()
        {
            var result = await service.DeleteEventAsync(Guid.NewGuid(), admin.Id);
            Assert.That(result, Is.EqualTo(EventServiceStatus.EventNotFound));
        }

        [Test]
        public async Task DeleteEvent_Admin_Success()
        {
            var result = await service.DeleteEventAsync(windEvent.Id, admin.Id);
            Assert.That(result, Is.EqualTo(EventServiceStatus.Success));
            events.Verify(r => r.SoftDelete(windEvent), Times.Once);
            events.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task DeleteEvent_PersistenceFailure_ReturnsFailure()
        {
            events.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());
            var result = await service.DeleteEventAsync(windEvent.Id, admin.Id);

            Assert.That(result, Is.EqualTo(EventServiceStatus.PersistenceFailed));
        }

        [Test]
        public async Task CancelEvent_UnknownUser_Forbidden()
        {
            var result = await service.CancelEventAsync(windEvent.Id, Guid.NewGuid());
            Assert.That(result, Is.EqualTo(EventServiceStatus.Forbidden));
        }

        [Test]
        public async Task CancelEvent_MissingEvent_NotFound()
        {
            var result = await service.CancelEventAsync(Guid.NewGuid(), admin.Id);
            Assert.That(result, Is.EqualTo(EventServiceStatus.EventNotFound));
        }

        [Test]
        public async Task CancelEvent_Admin_Success()
        {
            var result = await service.CancelEventAsync(windEvent.Id, admin.Id);
            Assert.That(result, Is.EqualTo(EventServiceStatus.Success));
            Assert.That(windEvent.Status, Is.EqualTo(EventStatus.Cancelled));
            events.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task CancelEvent_PersistenceFailure_ReturnsFailure()
        {
            events.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());
            var result = await service.CancelEventAsync(windEvent.Id, admin.Id);

            Assert.That(result, Is.EqualTo(EventServiceStatus.PersistenceFailed));
        }

        [Test]
        public async Task GetEventForEdit_UnknownUser_Forbidden()
        {
            var result = await service.GetEventForEditAsync(windEvent.Id, Guid.NewGuid());
            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.Forbidden));
        }

        [Test]
        public async Task GetEventForEdit_MissingEvent_NotFound()
        {
            var result = await service.GetEventForEditAsync(Guid.NewGuid(), admin.Id);
            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.EventNotFound));
        }

        [Test]
        public async Task GetEventForEdit_Admin_Success()
        {
            imageData.Add(ExistingPhoto());
            var result = await service.GetEventForEditAsync(windEvent.Id, admin.Id);

            Assert.That(result.Status, Is.EqualTo(EventServiceStatus.Success));
            Assert.That(result.Id, Is.EqualTo(windEvent.Id));
            Assert.That(result.Images.Single().Path, Is.EqualTo("/uploads/old0.jpg"));
        }

        [Test]
        public async Task CancelEvent_AlreadyCancelled_Idempotent()
        {
            windEvent.Status = EventStatus.Cancelled;
            var result = await service.CancelEventAsync(windEvent.Id, admin.Id);
            Assert.That(result, Is.EqualTo(EventServiceStatus.Success));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CancelEvent_FinishedEvent_InvalidStatus()
        {
            windEvent.End = now.AddDays(-1);
            var result = await service.CancelEventAsync(windEvent.Id, admin.Id);
            Assert.That(result, Is.EqualTo(EventServiceStatus.InvalidStatus));
            events.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task GetAllEvents_EmptyCatalog_ReturnsEmpty()
        {
            eventData.Clear();
            var result = await service.GetAllEventsAsync();
            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task GetAllEvents_OrdersAndCalculatesStatuses()
        {
            var ongoing = new Event { Start = now.AddDays(-1), End = now.AddDays(1) };
            var finished = new Event { Start = now.AddDays(-3), End = now.AddDays(-2) };
            var cancelled = new Event { Start = now.AddDays(1), End = now.AddDays(2), Status = EventStatus.Cancelled };
            eventData.AddRange(new[] { cancelled, finished, ongoing });
            var result = (await service.GetAllEventsAsync()).ToList();

            Assert.That(result.Select(e => e.Id), Is.EqualTo(new[] { ongoing.Id, windEvent.Id, finished.Id, cancelled.Id }));
            Assert.That(result.Select(e => e.Status), Is.EqualTo(new[] { "Ongoing", "Upcoming", "Finished", "Cancelled" }));
        }

        [Test]
        public async Task GetAllEvents_UsesOnlyMainEventImage()
        {
            var main = ExistingPhoto();
            var other = ExistingPhoto();
            other.EntityType = ImageEntityType.Item;
            other.Path = "/wrong.jpg";
            imageData.AddRange(new[] { other, ExistingPhoto(1), main });
            var result = await service.GetAllEventsAsync();

            Assert.That(result.Single().ImagePath, Is.EqualTo(main.Path));
        }

        [Test]
        public async Task GetEventDetails_MissingEvent_ReturnsNull()
        {
            var result = await service.GetEventDetailsAsync(Guid.NewGuid());
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetEventDetails_Upcoming_ReturnsDetailsAndOrderedImages()
        {
            imageData.AddRange(new[] { ExistingPhoto(1), ExistingPhoto() });
            var result = await service.GetEventDetailsAsync(windEvent.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Status, Is.EqualTo("Upcoming"));
            Assert.That(result.ImagePaths, Is.EqualTo(new[] { "/uploads/old0.jpg", "/uploads/old1.jpg" }));
        }

        [Test]
        public async Task GetEventDetails_Ongoing_ReturnsDetailsAndOrderedImages()
        {
            windEvent.Start = now.AddDays(-1);
            imageData.AddRange(new[] { ExistingPhoto(1), ExistingPhoto() });
            var result = await service.GetEventDetailsAsync(windEvent.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Status, Is.EqualTo("Ongoing"));
            Assert.That(result.ImagePaths, Is.EqualTo(new[] { "/uploads/old0.jpg", "/uploads/old1.jpg" }));
        }

        [Test]
        public async Task GetEventDetails_Finished_ReturnsDetailsAndOrderedImages()
        {
            windEvent.Start = now.AddDays(-3);
            windEvent.End = now.AddDays(-2);
            imageData.AddRange(new[] { ExistingPhoto(1), ExistingPhoto() });
            var result = await service.GetEventDetailsAsync(windEvent.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Status, Is.EqualTo("Finished"));
            Assert.That(result.ImagePaths, Is.EqualTo(new[] { "/uploads/old0.jpg", "/uploads/old1.jpg" }));
        }

        [Test]
        public async Task GetEventDetails_Cancelled_ReturnsDetailsAndOrderedImages()
        {
            windEvent.Status = EventStatus.Cancelled;
            imageData.AddRange(new[] { ExistingPhoto(1), ExistingPhoto() });
            var result = await service.GetEventDetailsAsync(windEvent.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Status, Is.EqualTo("Cancelled"));
            Assert.That(result.ImagePaths, Is.EqualTo(new[] { "/uploads/old0.jpg", "/uploads/old1.jpg" }));
        }


    }
}
