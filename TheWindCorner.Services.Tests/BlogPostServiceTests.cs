namespace TheWindCorner.Services.Tests
{
    using Microsoft.AspNetCore.Identity;
    using MockQueryable;
    using Moq;
    using NUnit.Framework;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.User;
    using TheWindCorner.Data.Repositories.Interfaces;
    using TheWindCorner.Services.Core;
    using TheWindCorner.Services.Core.Data.BlogPost.Enums;
    using TheWindCorner.Services.Core.Data.BlogPost.Request;
    using TheWindCorner.Services.Core.Data.Shared.Contracts;
    using TheWindCorner.Services.Core.Data.Shared.Enums;
    using TheWindCorner.Services.Core.Data.Shared.Request;
    using static TheWindCorner.Common.RoleConstants;

    [TestFixture]
    public class BlogPostServiceTests
    {
        private Mock<IRepository<BlogPost, Guid>> posts = null!;
        private Mock<IRepository<Image, Guid>> images = null!;
        private Mock<UserManager<ApplicationUser>> users = null!;
        private Mock<IImageStorageService> storage = null!;
        private BlogPostService service = null!;
        private ApplicationUser admin = null!;
        private BlogPost blogPost = null!;
        private List<BlogPost> blogPostData = null!;
        private List<Image> imageData = null!;

        [SetUp]
        public void SetUp()
        {
            admin = new ApplicationUser { UserName = "admin" };
            blogPost = new BlogPost { Title = "Wind article", ShortText = "A wind sports article.",
                FullText = "A full description of the article.", DateAdded = DateTime.UtcNow, CreatedById = admin.Id, CreatedBy = admin };

            blogPostData = new() { blogPost };
            imageData = new();
            posts = Repository<BlogPost>(blogPostData);
            images = Repository<Image>(imageData);
            users = new Mock<UserManager<ApplicationUser>>(Mock.Of<IUserStore<ApplicationUser>>(),
                null, null, null, null, null, null, null, null);

            users.Setup(u => u.FindByIdAsync(admin.Id.ToString())).ReturnsAsync(admin);
            users.Setup(u => u.IsInRoleAsync(admin, AdminRoleName)).ReturnsAsync(true);
            storage = new Mock<IImageStorageService>();
            storage.Setup(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), ImageStorageFolder.BlogPost)).ReturnsAsync("/uploads/new.jpg");

            storage.Setup(s => s.DeleteAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
            service = new BlogPostService(posts.Object, images.Object, users.Object, storage.Object);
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

        private SaveBlogPostRequestModel Request(bool edit = false) => new()
        {
            Id = edit ? blogPost.Id : null, UserId = admin.Id, Title = "Updated article",
            ShortText = "A new wind sports article.", FullText = "A full description of the new article."
        };

        private static ImageUploadRequestModel Photo() => new()
        {
            FileName = "photo.jpg", Length = 3, Content = new MemoryStream(new byte[] { 255, 216, 255 })
        };

        private Image ExistingPhoto(int order = 0) => new()
        {
            EntityId = blogPost.Id, EntityType = ImageEntityType.BlogPost, DisplayOrder = order, Path = $"/uploads/old{order}.jpg"
        };


        [Test]
        public async Task CreateBlogPost_InvalidTitle_RejectsRequest()
        {
            var request = Request(false);
            request.Title = "";
            var result = await service.CreateBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.InvalidRequest));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateBlogPost_UnknownUser_Forbidden()
        {
            var request = Request(false);
            request.UserId = Guid.NewGuid();
            var result = await service.CreateBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.Forbidden));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateBlogPost_DeletedUser_Forbidden()
        {
            var request = Request(false);
            admin.IsDeleted = true;
            var result = await service.CreateBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.Forbidden));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateBlogPost_RegularUser_Forbidden()
        {
            var request = Request(false);
            users.Setup(u => u.IsInRoleAsync(admin, AdminRoleName)).ReturnsAsync(false);
            var result = await service.CreateBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.Forbidden));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateBlogPost_InvalidImage_RejectsRequest()
        {
            var request = Request(false);
            var photo = Photo();
            photo.FileName = "photo.exe";
            request.Images.Add(photo);
            var result = await service.CreateBlogPostAsync(request);

            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.InvalidImage));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateBlogPost_PartialUploadFailure_CleansUp()
        {
            var request = Request(false);
            request.Images.AddRange(new[] { Photo(), Photo() });
            storage.SetupSequence(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), ImageStorageFolder.BlogPost)).ReturnsAsync("/uploads/first.jpg").ThrowsAsync(new IOException());

            var result = await service.CreateBlogPostAsync(request);

            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.ImageUploadFailed));
            storage.Verify(s => s.DeleteAsync("/uploads/first.jpg"), Times.Once);
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateBlogPost_PersistenceFailure_CleansUp()
        {
            var request = Request(false);
            request.Images.Add(Photo());
            posts.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());
            var result = await service.CreateBlogPostAsync(request);

            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.PersistenceFailed));
            storage.Verify(s => s.DeleteAsync("/uploads/new.jpg"), Times.Once);
        }

        [Test]
        public async Task EditBlogPost_InvalidTitle_RejectsRequest()
        {
            var request = Request(true);
            request.Title = "";
            var result = await service.EditBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.InvalidRequest));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_UnknownUser_Forbidden()
        {
            var request = Request(true);
            request.UserId = Guid.NewGuid();
            var result = await service.EditBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.Forbidden));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_DeletedUser_Forbidden()
        {
            var request = Request(true);
            admin.IsDeleted = true;
            var result = await service.EditBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.Forbidden));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_RegularUser_Forbidden()
        {
            var request = Request(true);
            users.Setup(u => u.IsInRoleAsync(admin, AdminRoleName)).ReturnsAsync(false);
            var result = await service.EditBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.Forbidden));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_InvalidImage_RejectsRequest()
        {
            var request = Request(true);
            var photo = Photo();
            photo.FileName = "photo.exe";
            request.Images.Add(photo);
            var result = await service.EditBlogPostAsync(request);

            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.InvalidImage));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_PartialUploadFailure_CleansUp()
        {
            var request = Request(true);
            request.Images.AddRange(new[] { Photo(), Photo() });
            request.ImageOrder.AddRange(new[] { "new:0", "new:1" });
            storage.SetupSequence(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), ImageStorageFolder.BlogPost)).ReturnsAsync("/uploads/first.jpg").ThrowsAsync(new IOException());

            var result = await service.EditBlogPostAsync(request);

            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.ImageUploadFailed));
            storage.Verify(s => s.DeleteAsync("/uploads/first.jpg"), Times.Once);
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_PersistenceFailure_CleansUp()
        {
            var request = Request(true);
            request.Images.Add(Photo());
            request.ImageOrder.Add("new:0");
            posts.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());
            var result = await service.EditBlogPostAsync(request);

            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.PersistenceFailed));
            storage.Verify(s => s.DeleteAsync("/uploads/new.jpg"), Times.Once);
        }

        [Test]
        public async Task CreateBlogPost_Admin_CreatesBlogPostWithImage()
        {
            var request = Request(false);
            request.Images.Add(Photo());
            var result = await service.CreateBlogPostAsync(request);

            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.Success));
            Assert.That(result.BlogPostId, Is.Not.Null);

            posts.Verify(r => r.AddAsync(It.Is<BlogPost>(e => e.Title == request.Title && e.CreatedById == admin.Id)), Times.Once);

            images.Verify(r => r.AddRangeAsync(It.Is<IEnumerable<Image>>(list => list.Count() == 1 && list.All(i => i.EntityId == result.BlogPostId && i.EntityType == ImageEntityType.BlogPost && i.DisplayOrder == 0))), Times.Once);
            posts.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task CreateBlogPost_Moderator_CanCreate()
        {
            var request = Request(false);
            users.Setup(u => u.IsInRoleAsync(admin, AdminRoleName)).ReturnsAsync(false);
            users.Setup(u => u.IsInRoleAsync(admin, ModeratorRoleName)).ReturnsAsync(true);
            var result = await service.CreateBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.Success));
        }

        [Test]
        public async Task CreateBlogPost_CleanupFailure_PreservesStatus()
        {
            var request = Request(false);
            request.Images.Add(Photo());
            posts.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());
            storage.Setup(s => s.DeleteAsync(It.IsAny<string>())).ThrowsAsync(new IOException());
            var result = await service.CreateBlogPostAsync(request);

            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.PersistenceFailed));
            storage.Verify(s => s.DeleteAsync("/uploads/new.jpg"), Times.Once);
        }

        [Test]
        public async Task EditBlogPost_MissingId_InvalidRequest()
        {
            var request = Request(true);
            request.Id = null;
            var result = await service.EditBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.InvalidRequest));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_EmptyId_InvalidRequest()
        {
            var request = Request(true);
            request.Id = Guid.Empty;
            var result = await service.EditBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.InvalidRequest));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_MissingBlogPost_NotFound()
        {
            var request = Request(true);
            request.Id = Guid.NewGuid();
            var result = await service.EditBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.BlogPostNotFound));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_NullExistingIds_InvalidImage()
        {
            var request = Request(true);
            request.ExistingImageIds = null!;
            var result = await service.EditBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.InvalidImage));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_NullOrder_InvalidImage()
        {
            var request = Request(true);
            request.ImageOrder = null!;
            var result = await service.EditBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.InvalidImage));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_TooManyCombinedImages_InvalidImage()
        {
            var request = Request(true);
            var old = ExistingPhoto();
            imageData.Add(old);
            request.ExistingImageIds.Add(old.Id);
            for (int i = 0; i < 5; i++) request.Images.Add(Photo());
            var result = await service.EditBlogPostAsync(request);

            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.InvalidImage));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_DuplicateIds_InvalidImage()
        {
            var request = Request(true);
            var old = ExistingPhoto();
            imageData.Add(old);
            request.ExistingImageIds.AddRange(new[] { old.Id, old.Id });
            var result = await service.EditBlogPostAsync(request);

            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.InvalidImage));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_ForeignId_InvalidImage()
        {
            var request = Request(true);
            request.ExistingImageIds.Add(Guid.NewGuid());
            var result = await service.EditBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.InvalidImage));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_MissingOrder_InvalidImage()
        {
            var request = Request(true);
            request.Images.Add(Photo());
            var result = await service.EditBlogPostAsync(request);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.InvalidImage));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_WrongOrder_InvalidImage()
        {
            var request = Request(true);
            request.Images.Add(Photo());
            request.ImageOrder.Add("new:1");
            var result = await service.EditBlogPostAsync(request);

            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.InvalidImage));
            posts.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditBlogPost_UpdatesFieldsAndImages()
        {
            var request = Request(true);
            var keep = ExistingPhoto();
            var remove = ExistingPhoto(1);
            imageData.AddRange(new[] { keep, remove });
            request.ExistingImageIds.Add(keep.Id);
            request.Images.Add(Photo());
            request.ImageOrder.AddRange(new[] { "new:0", $"existing:{keep.Id}" });
            var result = await service.EditBlogPostAsync(request);

            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.Success));
            Assert.That(blogPost.Title, Is.EqualTo(request.Title));
            Assert.That(blogPost.ShortText, Is.EqualTo(request.ShortText));
            Assert.That(blogPost.FullText, Is.EqualTo(request.FullText));
            Assert.That(keep.DisplayOrder, Is.EqualTo(1));

            images.Verify(r => r.Delete(remove), Times.Once);
            images.Verify(r => r.AddAsync(It.Is<Image>(i => i.EntityId == blogPost.Id && i.DisplayOrder == 0)), Times.Once);
            storage.Verify(s => s.DeleteAsync(remove.Path), Times.Once);
            posts.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task DeleteBlogPost_UnknownUser_Forbidden()
        {
            var result = await service.DeleteBlogPostAsync(blogPost.Id, Guid.NewGuid());
            Assert.That(result, Is.EqualTo(BlogPostServiceStatus.Forbidden));
        }

        [Test]
        public async Task DeleteBlogPost_MissingBlogPost_NotFound()
        {
            var result = await service.DeleteBlogPostAsync(Guid.NewGuid(), admin.Id);
            Assert.That(result, Is.EqualTo(BlogPostServiceStatus.BlogPostNotFound));
        }

        [Test]
        public async Task DeleteBlogPost_Admin_Success()
        {
            var result = await service.DeleteBlogPostAsync(blogPost.Id, admin.Id);
            Assert.That(result, Is.EqualTo(BlogPostServiceStatus.Success));
            posts.Verify(r => r.SoftDelete(blogPost), Times.Once);
            posts.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task DeleteBlogPost_PersistenceFailure_ReturnsFailure()
        {
            posts.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException());
            var result = await service.DeleteBlogPostAsync(blogPost.Id, admin.Id);
            Assert.That(result, Is.EqualTo(BlogPostServiceStatus.PersistenceFailed));
        }

        [Test]
        public async Task GetBlogPostForEdit_UnknownUser_Forbidden()
        {
            var result = await service.GetBlogPostForEditAsync(blogPost.Id, Guid.NewGuid());
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.Forbidden));
        }

        [Test]
        public async Task GetBlogPostForEdit_MissingBlogPost_NotFound()
        {
            var result = await service.GetBlogPostForEditAsync(Guid.NewGuid(), admin.Id);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.BlogPostNotFound));
        }

        [Test]
        public async Task GetBlogPostForEdit_Admin_Success()
        {
            imageData.Add(ExistingPhoto());
            var result = await service.GetBlogPostForEditAsync(blogPost.Id, admin.Id);
            Assert.That(result.Status, Is.EqualTo(BlogPostServiceStatus.Success));
            Assert.That(result.Id, Is.EqualTo(blogPost.Id));
            Assert.That(result.Images.Single().Path, Is.EqualTo("/uploads/old0.jpg"));
        }

        [Test]
        public async Task GetAllBlogPosts_EmptyCatalog_ReturnsEmpty()
        {
            blogPostData.Clear();
            var result = await service.GetAllBlogPostsAsync();
            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task GetAllBlogPosts_UsesOnlyMainBlogPostImage()
        {
            var main = ExistingPhoto();
            var other = ExistingPhoto();
            other.EntityType = ImageEntityType.Item;
            other.Path = "/wrong.jpg";
            imageData.AddRange(new[] { other, ExistingPhoto(1), main });
            var result = await service.GetAllBlogPostsAsync();

            Assert.That(result.Single().ImagePath, Is.EqualTo(main.Path));
        }

        [Test]
        public async Task GetBlogPostDetails_MissingBlogPost_ReturnsNull()
        {
            var result = await service.GetBlogPostDetailsAsync(Guid.NewGuid());
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetAllBlogPosts_OrdersNewestFirst()
        {
            var older = new BlogPost { DateAdded = blogPost.DateAdded.AddDays(-1) };
            var newer = new BlogPost { DateAdded = blogPost.DateAdded.AddDays(1) };
            blogPostData.AddRange(new[] { older, newer });
            var result = await service.GetAllBlogPostsAsync();

            Assert.That(result.Select(p => p.Id), Is.EqualTo(new[] { newer.Id, blogPost.Id, older.Id }));
        }

        [Test]
        public async Task GetBlogPostDetails_ReturnsAuthorAndOrderedImages()
        {
            var wrong = ExistingPhoto();
            wrong.EntityType = ImageEntityType.Item;
            imageData.AddRange(new[] { ExistingPhoto(1), wrong, ExistingPhoto() });
            var result = await service.GetBlogPostDetailsAsync(blogPost.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.AuthorUserName, Is.EqualTo(admin.UserName));
            Assert.That(result.FullText, Is.EqualTo(blogPost.FullText));
            Assert.That(result.ImagePaths, Is.EqualTo(new[] { "/uploads/old0.jpg", "/uploads/old1.jpg" }));
        }

        [Test]
        public async Task GetLatestBlogPosts_ReturnsOnlyThreeNewest()
        {
            for (int i = 1; i <= 4; i++)
                blogPostData.Add(new BlogPost { DateAdded = blogPost.DateAdded.AddDays(-i) });
            imageData.Add(ExistingPhoto());
            var result = (await service.GetLatestBlogPostsAsync()).ToList();

            Assert.That(result.Count, Is.EqualTo(3));
            Assert.That(result.Select(p => p.Id), Is.EqualTo(blogPostData.Take(3).Select(p => p.Id)));
            Assert.That(result[0].ImagePath, Is.EqualTo("/uploads/old0.jpg"));
        }

        [Test]
        public async Task GetLatestBlogPosts_EmptyCatalog_ReturnsEmpty()
        {
            blogPostData.Clear();
            Assert.That(await service.GetLatestBlogPostsAsync(), Is.Empty);
        }


    }
}
