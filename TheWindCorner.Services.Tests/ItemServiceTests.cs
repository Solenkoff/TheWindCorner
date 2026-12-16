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
    using TheWindCorner.Services.Core.Data.Item.Enums;
    using TheWindCorner.Services.Core.Data.Item.Request;
    using TheWindCorner.Services.Core.Data.Shared.Contracts;
    using TheWindCorner.Services.Core.Data.Shared.Enums;
    using TheWindCorner.Services.Core.Data.Shared.Request;

    [TestFixture]
    public class ItemServiceTests
    {
        private Mock<IRepository<Item, Guid>> items = null!;
        private Mock<IRepository<Image, Guid>> images = null!;
        private Mock<IRepository<ApplicationUser, Guid>> users = null!;
        private Mock<IRepository<UserFavoriteItem, (Guid, Guid)>> favorites = null!;
        private Mock<IImageStorageService> storage = null!;
        private ItemService service = null!;
        private ApplicationUser owner = null!;
        private ApplicationUser buyer = null!;
        private Item item = null!;
        private List<Item> itemData = null!;
        private List<Image> imageData = null!;
        private List<ApplicationUser> userData = null!;
        private List<UserFavoriteItem> favoriteData = null!;

        [SetUp]
        public void SetUp()
        {
            owner = new ApplicationUser { UserName = "seller" };
            buyer = new ApplicationUser { UserName = "buyer" };
            item = new Item { Title = "Windsurf board", Category = Category.Windsurf,
                ItemType = ItemType.Board, Price = 300, Description = "A board in good condition.",
                CreatedById = owner.Id, CreatedBy = owner, DateAdded = new DateTime(2026, 1, 1) };

            itemData = new() { item };
            imageData = new();
            userData = new() { owner, buyer };
            favoriteData = new();
            items = Repository<Item, Guid>(itemData);
            images = Repository<Image, Guid>(imageData);
            users = Repository<ApplicationUser, Guid>(userData);
            favorites = Repository<UserFavoriteItem, (Guid, Guid)>(favoriteData);
            users.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
                .ReturnsAsync((Guid id) => userData.FirstOrDefault(u => u.Id == id));

            storage = new Mock<IImageStorageService>();
            storage.Setup(r => r.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), ImageStorageFolder.Item))
                .ReturnsAsync("/uploads/new.jpg");

            storage.Setup(r => r.DeleteAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
            service = new ItemService(items.Object, images.Object, users.Object, storage.Object, favorites.Object);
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

        private CreateItemRequestModel CreateRequest() => new()
        {
            Category = "Windsurf", ItemType = "Board", Title = "New windsurf board",
            Description = "A board in excellent condition.", Price = 450, CreatedById = owner.Id
        };

        private EditItemRequestModel EditRequest() => new()
        {
            Id = item.Id, UserId = owner.Id, Category = "Windsurf", ItemType = "Board",
            Title = "Updated board", Description = "Updated board description.", Price = 500
        };

        private static ImageUploadRequestModel Photo() => new()
        {
            FileName = "photo.jpg", Length = 3, Content = new MemoryStream(new byte[] { 255, 216, 255 })
        };

        private Image ExistingPhoto(int order = 0) => new()
        {
            EntityId = item.Id, EntityType = ImageEntityType.Item, DisplayOrder = order, Path = "/uploads/old.jpg"
        };

        private UserFavoriteItem Favorite() => new()
        {
            UserId = buyer.Id, User = buyer, ItemId = item.Id, Item = item, DateAdded = DateTime.UtcNow
        };

        [Test]
        public async Task CreateItem_InvalidTitle_RejectsRequest()
        {
            // Arrange
            var request = CreateRequest();
            request.Title = "";

            // Act
            var result = await service.CreateItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.InvalidRequest));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateItem_InvalidCategory_RejectsRequest()
        {
            // Arrange
            var request = CreateRequest();
            request.Category = "invalid";

            // Act
            var result = await service.CreateItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.InvalidCategory));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateItem_InvalidType_RejectsRequest()
        {
            // Arrange
            var request = CreateRequest();
            request.ItemType = "invalid";

            // Act
            var result = await service.CreateItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.InvalidItemType));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateItem_IncompatibleType_RejectsRequest()
        {
            // Arrange
            var request = CreateRequest();
            request.ItemType = "Kite";

            // Act
            var result = await service.CreateItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.InvalidItemType));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateItem_InvalidImage_RejectsRequest()
        {
            // Arrange
            var request = CreateRequest();
            request.Images.Add(new ImageUploadRequestModel());

            // Act
            var result = await service.CreateItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.InvalidImage));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditItem_InvalidTitle_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.Title = "";

            // Act
            var result = await service.EditItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.InvalidRequest));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditItem_InvalidCategory_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.Category = "invalid";

            // Act
            var result = await service.EditItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.InvalidCategory));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditItem_InvalidType_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.ItemType = "invalid";

            // Act
            var result = await service.EditItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.InvalidItemType));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditItem_IncompatibleType_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.ItemType = "Kite";

            // Act
            var result = await service.EditItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.InvalidItemType));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditItem_InvalidImage_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.Images.Add(new ImageUploadRequestModel());

            // Act
            var result = await service.EditItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.InvalidImage));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateItem_MissingUser_ReturnsUserNotFound()
        {
            // Arrange
            var request = CreateRequest();
            request.CreatedById = Guid.NewGuid();

            // Act
            var result = await service.CreateItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.UserNotFound));
        }

        [Test]
        public async Task CreateItem_ValidRequest_PersistsItemAndImage()
        {
            // Arrange
            var request = CreateRequest();
            request.Images.Add(Photo());

            // Act
            var result = await service.CreateItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.Success));
            items.Verify(r => r.AddAsync(It.Is<Item>(i => i.Title == request.Title && i.CreatedById == owner.Id)), Times.Once);
            images.Verify(r => r.AddRangeAsync(It.Is<IEnumerable<Image>>(a => a.Count() == 1 && a.First().DisplayOrder == 0)), Times.Once);
            items.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task CreateItem_UploadFails_ReturnsFailure()
        {
            // Arrange
            var request = CreateRequest();
            request.Images.Add(Photo());
            storage.Setup(r => r.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), ImageStorageFolder.Item)).ThrowsAsync(new IOException());

            // Act
            var result = await service.CreateItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.ImageUploadFailed));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateItem_SaveFails_CleansUpUpload()
        {
            // Arrange
            var request = CreateRequest();
            request.Images.Add(Photo());
            items.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());

            // Act
            var result = await service.CreateItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.PersistenceFailed));
            storage.Verify(r => r.DeleteAsync("/uploads/new.jpg"), Times.Once);
        }

        [Test]
        public async Task EditItem_UploadFails_ReturnsFailure()
        {
            // Arrange
            var request = EditRequest();
            request.Images.Add(Photo());
            request.ImageOrder.Add("new:0");
            storage.Setup(r => r.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), ImageStorageFolder.Item)).ThrowsAsync(new IOException());

            // Act
            var result = await service.EditItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.ImageUploadFailed));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditItem_SaveFails_CleansUpUpload()
        {
            // Arrange
            var request = EditRequest();
            request.Images.Add(Photo());
            request.ImageOrder.Add("new:0");
            items.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());

            // Act
            var result = await service.EditItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.PersistenceFailed));
            storage.Verify(r => r.DeleteAsync("/uploads/new.jpg"), Times.Once);
        }

        [Test]
        public async Task EditItem_MissingItem_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.Id = Guid.NewGuid();

            // Act
            var result = await service.EditItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.ItemNotFound));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditItem_NonOwner_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.UserId = buyer.Id;

            // Act
            var result = await service.EditItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.Forbidden));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditItem_ForeignImage_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.ExistingImageIds.Add(Guid.NewGuid());

            // Act
            var result = await service.EditItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.InvalidImage));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditItem_InvalidOrder_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.Images.Add(Photo());

            // Act
            var result = await service.EditItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.InvalidImage));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditItem_TooManyImages_RejectsRequest()
        {
            // Arrange
            var request = EditRequest();
            request.ExistingImageIds.AddRange(Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()));

            // Act
            var result = await service.EditItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.InvalidImage));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditItem_ValidImageChanges_UpdatesListing()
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
            var result = await service.EditItemAsync(request);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.Success));
            Assert.That(item.Title, Is.EqualTo(request.Title));
            Assert.That(keep.DisplayOrder, Is.EqualTo(1));
            images.Verify(r => r.Delete(remove), Times.Once);
            images.Verify(r => r.AddAsync(It.Is<Image>(i => i.DisplayOrder == 0 && i.EntityId == item.Id)), Times.Once);
            storage.Verify(r => r.DeleteAsync(remove.Path), Times.Once);
        }

        [Test]
        public async Task DeleteItem_MissingItem_ReturnsItemNotFound()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.DeleteItemAsync(Guid.NewGuid(), owner.Id, false);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.ItemNotFound));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task DeleteItem_NonOwner_ReturnsForbidden()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.DeleteItemAsync(item.Id, buyer.Id, false);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.Forbidden));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task DeleteItem_Owner_ReturnsSuccess()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.DeleteItemAsync(item.Id, owner.Id, false);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.Success));
            items.Verify(r => r.SoftDelete(item), Times.Once);
        }

        [Test]
        public async Task DeleteItem_SaveFails_ReturnsFailure()
        {
            // Arrange
            items.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());

            // Act
            var result = await service.DeleteItemAsync(item.Id, owner.Id, false);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.PersistenceFailed));
        }

        [Test]
        public async Task MarkAsSold_MissingItem_ReturnsItemNotFound()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.MarkAsSoldAsync(Guid.NewGuid(), owner.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.ItemNotFound));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task MarkAsSold_NonOwner_ReturnsForbidden()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.MarkAsSoldAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.Forbidden));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task MarkAsSold_Owner_ReturnsSuccess()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.MarkAsSoldAsync(item.Id, owner.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.Success));
            Assert.That(item.IsSold, Is.True);
        }

        [Test]
        public async Task MarkAsSold_SaveFails_ReturnsFailure()
        {
            // Arrange
            items.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());

            // Act
            var result = await service.MarkAsSoldAsync(item.Id, owner.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.PersistenceFailed));
        }

        [Test]
        public async Task DeleteItem_PrivilegedUser_CanDelete()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.DeleteItemAsync(item.Id, buyer.Id, true);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.Success));
            items.Verify(r => r.SoftDelete(item), Times.Once);
        }

        [Test]
        public async Task MarkAsSold_AlreadySold_DoesNotSave()
        {
            // Arrange
            item.IsSold = true;

            // Act
            var result = await service.MarkAsSoldAsync(item.Id, owner.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.Success));
            items.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task GetContactSeller_MissingUser_ReturnsUserNotFound()
        {
            // Arrange
            buyer.IsDeleted = true;

            // Act
            var result = await service.GetContactSellerAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.UserNotFound));
        }

        [Test]
        public async Task GetContactSeller_MissingItem_ReturnsItemNotFound()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.GetContactSellerAsync(Guid.NewGuid(), buyer.Id);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.ItemNotFound));
        }

        [Test]
        public async Task GetContactSeller_Owner_ReturnsForbidden()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.GetContactSellerAsync(item.Id, owner.Id);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.Forbidden));
        }

        [Test]
        public async Task GetContactSeller_Sold_ReturnsItemSold()
        {
            // Arrange
            item.IsSold = true;

            // Act
            var result = await service.GetContactSellerAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.ItemSold));
        }

        [Test]
        public async Task GetContactSeller_Valid_ReturnsSuccess()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.GetContactSellerAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.Success));
            Assert.That(result.SellerUserName, Is.EqualTo(owner.UserName));
            Assert.That(result.Subject, Is.EqualTo(item.Title));
        }

        [Test]
        public async Task AddToFavorites_MissingUser_ReturnsUserNotFound()
        {
            // Arrange
            buyer.IsDeleted = true;

            // Act
            var result = await service.AddToFavoritesAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.UserNotFound));
        }

        [Test]
        public async Task AddToFavorites_MissingItem_ReturnsItemNotFound()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.AddToFavoritesAsync(Guid.NewGuid(), buyer.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.ItemNotFound));
        }

        [Test]
        public async Task AddToFavorites_Owner_ReturnsForbidden()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.AddToFavoritesAsync(item.Id, owner.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.Forbidden));
        }

        [Test]
        public async Task AddToFavorites_Sold_ReturnsItemSold()
        {
            // Arrange
            item.IsSold = true;

            // Act
            var result = await service.AddToFavoritesAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.ItemSold));
        }

        [Test]
        public async Task AddToFavorites_Valid_ReturnsSuccess()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.AddToFavoritesAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.Success));
            favorites.Verify(r => r.AddAsync(It.Is<UserFavoriteItem>(f => f.UserId == buyer.Id && f.ItemId == item.Id)), Times.Once);
        }

        [Test]
        public async Task GetContactSeller_DeletedSeller_Forbidden()
        {
            // Arrange
            owner.IsDeleted = true;

            // Act
            var result = await service.GetContactSellerAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.Forbidden));
        }

        [Test]
        public async Task AddToFavorites_Duplicate_AlreadyFavorited()
        {
            // Arrange
            favoriteData.Add(Favorite());

            // Act
            var result = await service.AddToFavoritesAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.AlreadyFavorited));
            favorites.Verify(r => r.AddAsync(It.IsAny<UserFavoriteItem>()), Times.Never);
        }

        [Test]
        public async Task AddToFavorites_SaveFails_ReturnsFailure()
        {
            // Arrange
            favorites.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());

            // Act
            var result = await service.AddToFavoritesAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.PersistenceFailed));
        }

        [Test]
        public async Task RemoveFromFavorites_MissingUser_ReturnsUserNotFound()
        {
            // Arrange
            buyer.IsDeleted = true;

            // Act
            var result = await service.RemoveFromFavoritesAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.UserNotFound));
        }

        [Test]
        public async Task RemoveFromFavorites_Absent_ReturnsSuccess()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.RemoveFromFavoritesAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.Success));
            favorites.Verify(r => r.Delete(It.IsAny<UserFavoriteItem>()), Times.Never);
        }

        [Test]
        public async Task RemoveFromFavorites_Present_ReturnsSuccess()
        {
            // Arrange
            var favorite = Favorite();
            favoriteData.Add(favorite);

            // Act
            var result = await service.RemoveFromFavoritesAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.Success));
            favorites.Verify(r => r.Delete(favorite), Times.Once);
        }

        [Test]
        public async Task RemoveFromFavorites_SaveFails_ReturnsPersistenceFailed()
        {
            // Arrange
            favoriteData.Add(Favorite());
            favorites.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());

            // Act
            var result = await service.RemoveFromFavoritesAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.PersistenceFailed));
        }

        [Test]
        public async Task ContactSeller_Valid_ReturnsSuccess()
        {
            // Arrange
            var request = new ContactSellerRequestModel { ItemId = item.Id, UserId = buyer.Id, Message = "Interested in your board." };

            // Act
            var result = await service.ContactSellerAsync(request);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.Success));
        }

        [Test]
        public async Task ContactSeller_Short_ReturnsInvalidRequest()
        {
            // Arrange
            var request = new ContactSellerRequestModel { ItemId = item.Id, UserId = buyer.Id, Message = "Hi" };

            // Act
            var result = await service.ContactSellerAsync(request);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.InvalidRequest));
        }

        [Test]
        public async Task ContactSeller_EmptyUser_ReturnsInvalidRequest()
        {
            // Arrange
            var request = new ContactSellerRequestModel { ItemId = item.Id, UserId = Guid.Empty, Message = "Interested in your board." };

            // Act
            var result = await service.ContactSellerAsync(request);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.InvalidRequest));
        }

        [Test]
        public async Task ContactSeller_Owner_ReturnsForbidden()
        {
            // Arrange
            var request = new ContactSellerRequestModel { ItemId = item.Id, UserId = owner.Id, Message = "Interested in your board." };

            // Act
            var result = await service.ContactSellerAsync(request);

            // Assert
            Assert.That(result, Is.EqualTo(ItemServiceStatus.Forbidden));
        }

        [Test]
        public async Task IsItemFavorited_Present_ReturnsTrue()
        {
            // Arrange
            favoriteData.Add(Favorite());

            // Act
            var result = await service.IsItemFavoritedAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result, Is.True);
        }

        [Test]
        public async Task IsItemFavorited_Absent_ReturnsFalse()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.IsItemFavoritedAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task GetItemForEdit_Missing_ReturnsItemNotFound()
        {
            // Arrange
            imageData.Add(ExistingPhoto());

            // Act
            var result = await service.GetItemForEditAsync(Guid.NewGuid(), owner.Id);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.ItemNotFound));
        }

        [Test]
        public async Task GetItemForEdit_NonOwner_ReturnsForbidden()
        {
            // Arrange
            imageData.Add(ExistingPhoto());

            // Act
            var result = await service.GetItemForEditAsync(item.Id, buyer.Id);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.Forbidden));
        }

        [Test]
        public async Task GetItemForEdit_Owner_ReturnsSuccess()
        {
            // Arrange
            imageData.Add(ExistingPhoto());

            // Act
            var result = await service.GetItemForEditAsync(item.Id, owner.Id);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ItemServiceStatus.Success));
            Assert.That(result.Images.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task GetItemDetails_Missing_ReturnsNull()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.GetItemDetailsAsync(Guid.NewGuid());

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetItemDetails_Existing_MapsDetails()
        {
            // Arrange
            imageData.Add(ExistingPhoto());

            // Act
            var result = await service.GetItemDetailsAsync(item.Id);

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.SellerUserName, Is.EqualTo(owner.UserName));
            Assert.That(result.ImagePaths, Is.EqualTo(new[] { "/uploads/old.jpg" }));
        }

        [Test]
        public async Task GetAllItems_InvalidCategory_ReturnsEmpty()
        {
            // Arrange
            // Default fixture.

            // Act
            var result = await service.GetAllItemsAsync("invalid");

            // Assert
            Assert.That(result.TotalItems, Is.Zero);
        }

        [Test]
        public async Task GetAllItems_CategoryFilter_ReturnsMatchingItems()
        {
            // Arrange
            itemData.Add(new Item { Category = Category.Kitesurf });

            // Act
            var result = await service.GetAllItemsAsync("windsurf");

            // Assert
            Assert.That(result.Items.Select(i => i.Id), Is.EqualTo(new[] { item.Id }));
        }

        [Test]
        public async Task GetAllItems_PageTooHigh_ClampsToLastPage()
        {
            // Arrange
            for (int i = 0; i < 12; i++) itemData.Add(new Item { Title = "Board", DateAdded = item.DateAdded.AddDays(i + 1) });

            // Act
            var result = await service.GetAllItemsAsync(page: 99);

            // Assert
            Assert.That(result.CurrentPage, Is.EqualTo(2));
            Assert.That(result.Items.Select(i => i.Id), Is.EqualTo(new[] { item.Id }));
        }

        [Test]
        public async Task GetAllItems_SoldItems_AppearLast()
        {
            // Arrange
            var sold = new Item { IsSold = true, DateAdded = item.DateAdded.AddDays(1) };
            itemData.Add(sold);

            // Act
            var result = await service.GetAllItemsAsync();

            // Assert
            Assert.That(result.Items.Select(i => i.Id), Is.EqualTo(new[] { item.Id, sold.Id }));
        }

        [Test]
        public async Task GetLatestItems_ReturnsFourNewestActive()
        {
            // Arrange
            for (int i = 1; i <= 5; i++) itemData.Add(new Item { Title = "Board", DateAdded = item.DateAdded.AddDays(i) });
            itemData.Add(new Item { IsSold = true, DateAdded = item.DateAdded.AddDays(10) });

            // Act
            var result = await service.GetLatestItemsAsync();

            // Assert
            Assert.That(result.Select(i => i.Id), Is.EqualTo(itemData.Where(i => !i.IsSold).OrderByDescending(i => i.DateAdded).Take(4).Select(i => i.Id)));
        }

        [Test]
        public async Task GetFavoriteItems_FiltersByUserAndDeletedItem()
        {
            // Arrange
            favoriteData.Add(Favorite());
            var deleted = new Item { IsDeleted = true };
            favoriteData.Add(new UserFavoriteItem { UserId = buyer.Id, User = buyer, ItemId = deleted.Id, Item = deleted });
            favoriteData.Add(new UserFavoriteItem { UserId = owner.Id, User = owner, ItemId = item.Id, Item = item });

            // Act
            var result = await service.GetFavoriteItemsAsync(buyer.Id);

            // Assert
            Assert.That(result.Items.Select(i => i.Id), Is.EqualTo(new[] { item.Id }));
        }


    }
}
