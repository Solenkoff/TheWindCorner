namespace TheWindCorner.Services.Tests
{
    using System.Linq.Expressions;
    using NUnit.Framework;
    using MockQueryable;
    using Moq;

    using TheWindCorner.Data.Models.User;
    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Repositories.Interfaces;
    using TheWindCorner.Services.Core;
    using TheWindCorner.Services.Core.Data.WantedItem.Enums;
    using TheWindCorner.Services.Core.Data.WantedItem.Request;
    using TheWindCorner.Services.Core.Data.Shared.Enums;
    using TheWindCorner.Services.Core.Data.Shared.Request;
    using TheWindCorner.Services.Core.Data.Shared.Contracts;


    [TestFixture]
    public class WantedItemServiceTests
    {
        private Mock<IRepository<WantedItem, Guid>> items = null!;
        private Mock<IRepository<Image, Guid>> images = null!;
        private Mock<IRepository<ApplicationUser, Guid>> users = null!;
        private Mock<IImageStorageService> storage = null!;
        private WantedItemService service = null!;
        private ApplicationUser owner = null!;
        private ApplicationUser buyer = null!;
        private WantedItem item = null!;
        private List<WantedItem> itemData = null!;
        private List<Image> imageData = null!;
        private List<ApplicationUser> userData = null!;

        [SetUp]
        public void SetUp()
        {
            owner = new ApplicationUser { UserName = "seller" };
            buyer = new ApplicationUser { UserName = "buyer" };
            item = new WantedItem { Title = "Windsurf board", Category = Category.Windsurf,
                Description = "A board in good condition.",
                CreatedById = owner.Id, CreatedBy = owner, DateAdded = new DateTime(2026, 1, 1) };

            itemData = new() { item };
            imageData = new();
            userData = new() { owner, buyer };
            items = Repository<WantedItem, Guid>(itemData);
            images = Repository<Image, Guid>(imageData);
            users = Repository<ApplicationUser, Guid>(userData);
            users.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
                .ReturnsAsync((Guid id) => userData.FirstOrDefault(u => u.Id == id));

            storage = new Mock<IImageStorageService>();
            storage.Setup(r => r.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), ImageStorageFolder.WantedItem))
                .ReturnsAsync("/uploads/new.jpg");

            storage.Setup(r => r.DeleteAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
            service = new WantedItemService(items.Object, images.Object, users.Object, storage.Object);
        }

        private static Mock<IRepository<T, TId>> Repository<T, TId>(List<T> data) where T : class
        {
            var mock = new Mock<IRepository<T, TId>>();

            mock.Setup(r => r.All()).Returns(() => data.BuildMock());
            mock.Setup(r => r.AllAsNoTracking()).Returns(() => data.BuildMock());
            mock.Setup(r => r.FirstOrDefaultAsync(It.IsAny<Expression<Func<T, bool>>>()))
                .ReturnsAsync((Expression<Func<T, bool>> predicate) => data.FirstOrDefault(predicate.Compile()));

            mock.Setup(r => r.AddAsync(It.IsAny<T>())).Returns(Task.CompletedTask);
            mock.Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<T>>())).Returns(Task.CompletedTask);
            mock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(1);

            return mock;
        }

        private CreateWantedItemRequestModel CreateRequest() => new()
        {
            Category = "Windsurf", Title = "New windsurf board",
            Description = "A board in excellent condition.", CreatedById = owner.Id
        };

        private EditWantedItemRequestModel EditRequest() => new()
        {
            Id = item.Id, UserId = owner.Id, Category = "Windsurf",
            Title = "Updated board", Description = "Updated board description."
        };

        private static ImageUploadRequestModel Photo() => new()
        {
            FileName = "photo.jpg", Length = 3, Content = new MemoryStream(new byte[] { 255, 216, 255 })
        };

        private Image ExistingPhoto(int order = 0) => new()
        {
            EntityId = item.Id, EntityType = ImageEntityType.WantedItem, DisplayOrder = order, Path = "/uploads/old.jpg"
        };



        [Test]
        public async Task CreateWantedItem_InvalidTitle_RejectsRequest()
        {
            // Arrange
            var request = CreateRequest();
            request.Title = "";

            // Act
            var result = await service.CreateWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.InvalidRequest));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateWantedItem_InvalidCategory_RejectsRequest()
        {
            // Arrange
            var request = CreateRequest();
            request.Category = "invalid";

            // Act
            var result = await service.CreateWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.InvalidCategory));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateWantedItem_InvalidImage_RejectsRequest()
        {
            // Arrange
            var request = CreateRequest();
            request.Images.Add(new ImageUploadRequestModel());

            // Act
            var result = await service.CreateWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.InvalidImage));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditWantedItem_InvalidTitle_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.Title = "";

            // Act
            var result = await service.EditWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.InvalidRequest));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditWantedItem_InvalidCategory_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.Category = "invalid";

            // Act
            var result = await service.EditWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.InvalidCategory));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditWantedItem_InvalidImage_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.Images.Add(new ImageUploadRequestModel());

            // Act
            var result = await service.EditWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.InvalidImage));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateWantedItem_MissingUser_ReturnsUserNotFound()
        {
            // Arrange
            var request = CreateRequest();
            request.CreatedById = Guid.NewGuid();

            // Act
            var result = await service.CreateWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.UserNotFound));
        }

        [Test]
        public async Task CreateWantedItem_ValidRequest_PersistsItemAndImage()
        {
            // Arrange
            var request = CreateRequest();
            request.Images.Add(Photo());

            // Act
            var result = await service.CreateWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.Success));
            items.Verify(r => r.AddAsync(It.Is<WantedItem>(i => i.Title == request.Title && i.CreatedById == owner.Id)), Times.Once);
            images.Verify(r => r.AddRangeAsync(It.Is<IEnumerable<Image>>(a => a.Count() == 1 && a.First().DisplayOrder == 0)), Times.Once);
            items.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task CreateWantedItem_UploadFails_ReturnsFailure()
        {
            // Arrange
            var request = CreateRequest();
            request.Images.Add(Photo());
            storage.Setup(r => r.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), ImageStorageFolder.WantedItem)).ThrowsAsync(new IOException());

            // Act
            var result = await service.CreateWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.ImageUploadFailed));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateWantedItem_SaveFails_CleansUpUpload()
        {
            // Arrange
            var request = CreateRequest();
            request.Images.Add(Photo());
            items.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());

            // Act
            var result = await service.CreateWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.PersistenceFailed));
            storage.Verify(r => r.DeleteAsync("/uploads/new.jpg"), Times.Once);
        }

        [Test]
        public async Task EditWantedItem_UploadFails_ReturnsFailure()
        {
            // Arrange
            var request = EditRequest();
            request.Images.Add(Photo());
            request.ImageOrder.Add("new:0");
            storage.Setup(r => r.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), ImageStorageFolder.WantedItem)).ThrowsAsync(new IOException());

            // Act
            var result = await service.EditWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.ImageUploadFailed));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditWantedItem_SaveFails_CleansUpUpload()
        {
            // Arrange
            var request = EditRequest();
            request.Images.Add(Photo());
            request.ImageOrder.Add("new:0");
            items.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());

            // Act
            var result = await service.EditWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.PersistenceFailed));
            storage.Verify(r => r.DeleteAsync("/uploads/new.jpg"), Times.Once);
        }

        [Test]
        public async Task EditWantedItem_MissingItem_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.Id = Guid.NewGuid();

            // Act
            var result = await service.EditWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.WantedItemNotFound));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditWantedItem_NonOwner_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.UserId = buyer.Id;

            // Act
            var result = await service.EditWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.Forbidden));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditWantedItem_ForeignImage_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.ExistingImageIds.Add(Guid.NewGuid());

            // Act
            var result = await service.EditWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.InvalidImage));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditWantedItem_InvalidOrder_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.Images.Add(Photo());

            // Act
            var result = await service.EditWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.InvalidImage));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditWantedItem_TooManyImages_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.ExistingImageIds.AddRange(Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()));

            // Act
            var result = await service.EditWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.InvalidImage));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditWantedItem_ValidImageChanges_UpdatesListing()
        {
            // Arrange
            var request = EditRequest();
            var keep = ExistingPhoto(0);
            var remove = ExistingPhoto(1);
            imageData.AddRange(new[] { keep, remove });
            request.ExistingImageIds.Add(keep.Id);
            request.Images.Add(Photo());
            request.ImageOrder.AddRange(new[] { "new:0", $"existing:{keep.Id}" });

            // Act
            var result = await service.EditWantedItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.Success));
            Assert.That(item.Title, Is.EqualTo(request.Title));
            Assert.That(keep.DisplayOrder, Is.EqualTo(1));
            images.Verify(r => r.Delete(remove), Times.Once);
            images.Verify(r => r.AddAsync(It.Is<Image>(i => i.DisplayOrder == 0 && i.EntityId == item.Id)), Times.Once);
            storage.Verify(r => r.DeleteAsync(remove.Path), Times.Once);
        }

        [Test]
        public async Task DeleteWantedItem_MissingItem_ReturnsWantedItemNotFound()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.DeleteWantedItemAsync(Guid.NewGuid(), owner.Id, false);

            // Assert
            Assert.That(result, Is.EqualTo(WantedItemServiceStatus.WantedItemNotFound));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task DeleteWantedItem_NonOwner_ReturnsForbidden()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.DeleteWantedItemAsync(item.Id, buyer.Id, false);

            // Assert
            Assert.That(result, Is.EqualTo(WantedItemServiceStatus.Forbidden));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task DeleteWantedItem_Owner_ReturnsSuccess()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.DeleteWantedItemAsync(item.Id, owner.Id, false);

            // Assert
            Assert.That(result, Is.EqualTo(WantedItemServiceStatus.Success));
            items.Verify(r => r.SoftDelete(item), Times.Once);
        }

        [Test]
        public async Task DeleteWantedItem_SaveFails_ReturnsFailure()
        {
            // Arrange
            items.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());

            // Act
            var result = await service.DeleteWantedItemAsync(item.Id, owner.Id, false);

            // Assert
            Assert.That(result, Is.EqualTo(WantedItemServiceStatus.PersistenceFailed));
        }

        [Test]
        public async Task MarkAsFulfilled_MissingItem_ReturnsWantedItemNotFound()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.MarkAsFulfilledAsync(Guid.NewGuid(), owner.Id);

            // Assert
            Assert.That(result, Is.EqualTo(WantedItemServiceStatus.WantedItemNotFound));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task MarkAsFulfilled_NonOwner_ReturnsForbidden()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.MarkAsFulfilledAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result, Is.EqualTo(WantedItemServiceStatus.Forbidden));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task MarkAsFulfilled_Owner_ReturnsSuccess()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.MarkAsFulfilledAsync(item.Id, owner.Id);

            // Assert
            Assert.That(result, Is.EqualTo(WantedItemServiceStatus.Success));
            Assert.That(item.IsFulfilled, Is.True);
        }

        [Test]
        public async Task MarkAsFulfilled_SaveFails_ReturnsFailure()
        {
            // Arrange
            items.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());

            // Act
            var result = await service.MarkAsFulfilledAsync(item.Id, owner.Id);

            // Assert
            Assert.That(result, Is.EqualTo(WantedItemServiceStatus.PersistenceFailed));
        }

        [Test]
        public async Task DeleteWantedItem_PrivilegedUser_CanDelete()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.DeleteWantedItemAsync(item.Id, buyer.Id, true);

            // Assert
            Assert.That(result, Is.EqualTo(WantedItemServiceStatus.Success));
            items.Verify(r => r.SoftDelete(item), Times.Once);
        }

        [Test]
        public async Task MarkAsFulfilled_AlreadyFulfilled_DoesNotSave()
        {
            // Arrange
            item.IsFulfilled = true;

            // Act
            var result = await service.MarkAsFulfilledAsync(item.Id, owner.Id);

            // Assert
            Assert.That(result, Is.EqualTo(WantedItemServiceStatus.Success));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task GetWantedItemForEdit_Missing_ReturnsWantedItemNotFound()
        {
            // Arrange
            imageData.Add(ExistingPhoto());

            // Act
            var result = await service.GetWantedItemForEditAsync(Guid.NewGuid(), owner.Id);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.WantedItemNotFound));
        }

        [Test]
        public async Task GetWantedItemForEdit_NonOwner_ReturnsForbidden()
        {
            // Arrange
            imageData.Add(ExistingPhoto());

            // Act
            var result = await service.GetWantedItemForEditAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.Forbidden));
        }

        [Test]
        public async Task GetWantedItemForEdit_Owner_ReturnsSuccess()
        {
            // Arrange
            imageData.Add(ExistingPhoto());

            // Act
            var result = await service.GetWantedItemForEditAsync(item.Id, owner.Id);

            // Assert
            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.Success));
            Assert.That(result.Images.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task GetWantedItemDetails_Missing_ReturnsNull()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.GetWantedItemDetailsAsync(Guid.NewGuid());

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetWantedItemDetails_Existing_MapsDetails()
        {
            // Arrange
            imageData.Add(ExistingPhoto());

            // Act
            var result = await service.GetWantedItemDetailsAsync(item.Id);

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.AuthorUserName, Is.EqualTo(owner.UserName));
            Assert.That(result.ImagePaths, Is.EqualTo(new[] { "/uploads/old.jpg" }));
        }

        [Test]
        public async Task GetAllWantedItems_PageTooHigh_ClampsToLastPage()
        {
            // Arrange
            for (int i = 0; i < 12; i++) itemData.Add(new WantedItem { Title = "Board", DateAdded = item.DateAdded.AddDays(i + 1) });

            // Act
            var result = await service.GetAllWantedItemsAsync(page: 99);

            // Assert
            Assert.That(result.CurrentPage, Is.EqualTo(2));
            Assert.That(result.Items.Select(i => i.Id), Is.EqualTo(new[] { item.Id }));
        }

        [Test]
        public async Task GetAllWantedItems_FulfilledItems_AppearLast()
        {
            // Arrange
            var fulfilled = new WantedItem { IsFulfilled = true, DateAdded = item.DateAdded.AddDays(1) };
            itemData.Add(fulfilled);

            // Act
            var result = await service.GetAllWantedItemsAsync();

            // Assert
            Assert.That(result.Items.Select(i => i.Id), Is.EqualTo(new[] { item.Id, fulfilled.Id }));
        }

        [Test]
        public async Task GetAllWantedItems_EmptyCatalog_ClampsToFirstPage()
        {
            itemData.Clear();
            var result = await service.GetAllWantedItemsAsync(99);

            Assert.That(result.CurrentPage, Is.EqualTo(1));
            Assert.That(result.TotalItems, Is.Zero);
            Assert.That(result.Items, Is.Empty);
        }

        [Test]
        public async Task GetAllWantedItems_UsesOnlyMainWantedImage()
        {
            var main = ExistingPhoto();
            var secondary = ExistingPhoto(1);
            secondary.Path = "/uploads/secondary.jpg";
            var unrelated = ExistingPhoto();
            unrelated.EntityType = ImageEntityType.Item;
            unrelated.Path = "/uploads/unrelated.jpg";
            imageData.AddRange(new[] { unrelated, secondary, main });
            var result = await service.GetAllWantedItemsAsync(0);

            Assert.That(result.CurrentPage, Is.EqualTo(1));
            Assert.That(result.Items.Single().ImagePath, Is.EqualTo(main.Path));
        }

        [Test]
        public async Task CreateWantedItem_PartialUploadFailure_CleansUpFirstImage()
        {
            var request = CreateRequest();
            request.Images.AddRange(new[] { Photo(), Photo() });
            storage.SetupSequence(r => r.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), ImageStorageFolder.WantedItem))
                .ReturnsAsync("/uploads/first.jpg").ThrowsAsync(new IOException());
            var result = await service.CreateWantedItemAsync(request);

            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.ImageUploadFailed));
            storage.Verify(r => r.DeleteAsync("/uploads/first.jpg"), Times.Once);
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditWantedItem_DuplicateImageIds_RejectsRequest()
        {
            var photo = ExistingPhoto();
            imageData.Add(photo);
            var request = EditRequest();
            request.ExistingImageIds.AddRange(new[] { photo.Id, photo.Id });
            var result = await service.EditWantedItemAsync(request);

            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.InvalidImage));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateWantedItem_CleanupFails_PreservesOriginalFailureStatus()
        {
            var request = CreateRequest();
            request.Images.Add(Photo());
            items.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());
            storage.Setup(r => r.DeleteAsync(It.IsAny<string>())).ThrowsAsync(new IOException());
            var result = await service.CreateWantedItemAsync(request);

            Assert.That(result.Status, Is.EqualTo(WantedItemServiceStatus.PersistenceFailed));
            storage.Verify(r => r.DeleteAsync("/uploads/new.jpg"), Times.Once);
        }


    }
}
