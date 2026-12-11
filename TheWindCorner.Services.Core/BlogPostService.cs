namespace TheWindCorner.Services.Core
{
    using Microsoft.EntityFrameworkCore;
    using Microsoft.AspNetCore.Identity;

    using TheWindCorner.Data.Models.User;
    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Repositories.Interfaces;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.BlogPost.Enums;
    using TheWindCorner.Services.Core.Data.BlogPost.Request;
    using TheWindCorner.Services.Core.Data.BlogPost.Response;
    using TheWindCorner.Services.Core.Data.Shared.Enums;
    using TheWindCorner.Services.Core.Data.Shared.Contracts;
    using TheWindCorner.Services.Core.Data.Shared.Utilities;
    using TheWindCorner.Services.Common.Utilities;

    using static TheWindCorner.Common.RoleConstants;

    public class BlogPostService : IBlogPostService
    {
        private readonly IRepository<BlogPost, Guid> blogPostRepository;
        private readonly IRepository<Image, Guid> imageRepository;
        private readonly IImageStorageService imageStorageService;
        private readonly UserManager<ApplicationUser> userManager;

        public BlogPostService(
            IRepository<BlogPost, Guid> blogPostRepository,
            IRepository<Image, Guid> imageRepository,
            UserManager<ApplicationUser> userManager,
            IImageStorageService imageStorageService)
        {
            this.blogPostRepository = blogPostRepository;
            this.imageRepository = imageRepository;
            this.userManager = userManager;
            this.imageStorageService = imageStorageService;
        }


        public async Task<IEnumerable<GetAllBlogPostsResponseModel>> GetAllBlogPostsAsync()
        {
            IQueryable<Image> images = this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.BlogPost
                           && img.DisplayOrder == 0);

            var blogPosts = await this.blogPostRepository
                .AllAsNoTracking()
                .OrderByDescending(bp => bp.DateAdded)
                .ThenBy(bp => bp.Id)
                .Select(bp => new GetAllBlogPostsResponseModel
                {
                    Id = bp.Id,
                    Title = bp.Title,
                    ShortText = bp.ShortText,
                    DateAdded = bp.DateAdded,
                    ImagePath = images
                        .Where(img => img.EntityId == bp.Id)
                        .Select(img => img.Path)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return blogPosts;
        }

        public async Task<GetBlogPostDetailsResponseModel?> GetBlogPostDetailsAsync(Guid id)
        {
            IQueryable<string> imagePaths = this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.BlogPost
                           && img.EntityId == id)
                .OrderBy(img => img.DisplayOrder)
                .Select(img => img.Path);

            GetBlogPostDetailsResponseModel? blogPost = await this.blogPostRepository
                    .AllAsNoTracking()
                    .Where(bp => bp.Id == id)
                    .Select(bp => new GetBlogPostDetailsResponseModel
                    {
                        Id = bp.Id,
                        Title = bp.Title,
                        ShortText = bp.ShortText,
                        FullText = bp.FullText,
                        DateAdded = bp.DateAdded,
                        AuthorUserName = bp.CreatedBy.UserName!,
                        ImagePaths = imagePaths.ToList()
                    })
                    .FirstOrDefaultAsync();

            return blogPost;
        }

        public async Task<SaveBlogPostResponseModel> CreateBlogPostAsync(SaveBlogPostRequestModel request)
        {
            if (!BasicModelValidator.IsValid(request))
            {
                return new SaveBlogPostResponseModel
                {
                    Status = BlogPostServiceStatus.InvalidRequest
                };
            }

            if (!await this.CanManageBlogPostsAsync(request.UserId))
            {
                return new SaveBlogPostResponseModel
                {
                    Status = BlogPostServiceStatus.Forbidden
                };
            }

            var imageValidation =
                ImageUploadValidator.Validate(request.Images);

            if (!imageValidation.IsValid)
            {
                return new SaveBlogPostResponseModel
                {
                    Status = BlogPostServiceStatus.InvalidImage,
                    ErrorMessage = imageValidation.ErrorMessage
                };
            }

            var uploadedImagePaths = new List<string>();

            try
            {
                foreach (var image in request.Images)
                {
                    string extension = Path.GetExtension(image.FileName);

                    string imagePath = await this.imageStorageService
                        .UploadAsync(
                            image.Content,
                            extension,
                            ImageStorageFolder.BlogPost);

                    uploadedImagePaths.Add(imagePath);
                }
            }
            catch
            {
                await this.CleanupUploadedImagesAsync(uploadedImagePaths);

                return new SaveBlogPostResponseModel
                {
                    Status = BlogPostServiceStatus.ImageUploadFailed
                };
            }

            try
            {
                var blogPost = new BlogPost
                {
                    Title = request.Title,
                    ShortText = request.ShortText,
                    FullText = request.FullText,
                    CreatedById = request.UserId
                };

                await this.blogPostRepository.AddAsync(blogPost);

                var images = uploadedImagePaths
                    .Select((path, index) => new Image
                    {
                        Path = path,
                        EntityType = ImageEntityType.BlogPost,
                        EntityId = blogPost.Id,
                        DisplayOrder = index
                    })
                    .ToList();

                await this.imageRepository.AddRangeAsync(images);

                await this.blogPostRepository.SaveChangesAsync();

                return new SaveBlogPostResponseModel
                {
                    Status = BlogPostServiceStatus.Success,
                    BlogPostId = blogPost.Id
                };
            }
            catch
            {
                await this.CleanupUploadedImagesAsync(uploadedImagePaths);

                return new SaveBlogPostResponseModel
                {
                    Status = BlogPostServiceStatus.PersistenceFailed
                };
            }
        }



        private async Task<bool> CanManageBlogPostsAsync(Guid userId)
        {
            ApplicationUser? user = await this.userManager
                .FindByIdAsync(userId.ToString());

            if (user == null || user.IsDeleted)
            {
                return false;
            }

            return await this.userManager.IsInRoleAsync(user, AdminRoleName)
                || await this.userManager.IsInRoleAsync(user, ModeratorRoleName);
        }

        private async Task CleanupUploadedImagesAsync(IEnumerable<string> uploadedImagePaths)
        {
            foreach (string imagePath in uploadedImagePaths)
            {
                try
                {
                    await this.imageStorageService.DeleteAsync(imagePath);
                }
                catch
                {
                    // Cleanup failure should not hide the original operation failure.
                }
            }
        }


    }
}