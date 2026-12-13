namespace TheWindCorner.Services.Core
{
    using Microsoft.EntityFrameworkCore;
    using Microsoft.AspNetCore.Identity;

    using TheWindCorner.Data.Models.User;
    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Repositories.Interfaces;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.Item.Response;
    using TheWindCorner.Services.Core.Data.BlogPost.Enums;
    using TheWindCorner.Services.Core.Data.BlogPost.Request;
    using TheWindCorner.Services.Core.Data.BlogPost.Response;
    using TheWindCorner.Services.Core.Data.Shared.Enums;
    using TheWindCorner.Services.Core.Data.Shared.Contracts;
    using TheWindCorner.Services.Core.Data.Shared.Utilities;
    using TheWindCorner.Services.Common.Utilities;

    using static TheWindCorner.Common.InputValidationConstants.Image;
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

        public async Task<GetBlogPostForEditResponseModel> GetBlogPostForEditAsync(Guid id, Guid userId)
        {
            if (!await this.CanManageBlogPostsAsync(userId))
            {
                return new GetBlogPostForEditResponseModel
                {
                    Status = BlogPostServiceStatus.Forbidden
                };
            }

            BlogPost? blogPost = await this.blogPostRepository
                .AllAsNoTracking()
                .FirstOrDefaultAsync(bp => bp.Id == id);

            if (blogPost == null)
            {
                return new GetBlogPostForEditResponseModel
                {
                    Status = BlogPostServiceStatus.BlogPostNotFound
                };
            }

            List<ItemImageResponseModel> images = await this.imageRepository
                    .AllAsNoTracking()
                    .Where(img => img.EntityType == ImageEntityType.BlogPost
                               && img.EntityId == id)
                    .OrderBy(img => img.DisplayOrder)
                    .Select(img => new ItemImageResponseModel
                    {
                        Id = img.Id,
                        Path = img.Path,
                        DisplayOrder = img.DisplayOrder
                    })
                    .ToListAsync();

            return new GetBlogPostForEditResponseModel
            {
                Status = BlogPostServiceStatus.Success,
                Id = blogPost.Id,
                Title = blogPost.Title,
                ShortText = blogPost.ShortText,
                FullText = blogPost.FullText,
                Images = images
            };

        }

        public async Task<SaveBlogPostResponseModel> EditBlogPostAsync(SaveBlogPostRequestModel request)
        {
            if (!BasicModelValidator.IsValid(request)
                || !request.Id.HasValue
                || request.Id.Value == Guid.Empty)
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

            BlogPost? blogPost = await this.blogPostRepository
                .All()
                .FirstOrDefaultAsync(bp => bp.Id == request.Id.Value);

            if (blogPost == null)
            {
                return new SaveBlogPostResponseModel
                {
                    Status = BlogPostServiceStatus.BlogPostNotFound
                };
            }

            var imageValidation = ImageUploadValidator.Validate(request.Images);

            if (!imageValidation.IsValid)
            {
                return new SaveBlogPostResponseModel
                {
                    Status = BlogPostServiceStatus.InvalidImage,
                    ErrorMessage = imageValidation.ErrorMessage
                };
            }

            List<Image> existingImages = await this.imageRepository
                .All()
                .Where(img => img.EntityType == ImageEntityType.BlogPost
                           && img.EntityId == blogPost.Id)
                .ToListAsync();

            if (request.ExistingImageIds == null
                || request.ImageOrder == null
                || request.ExistingImageIds.Count + request.Images.Count > ItemMaxImageCount)
            {
                return new SaveBlogPostResponseModel
                {
                    Status = BlogPostServiceStatus.InvalidImage,
                    ErrorMessage = $"An article can contain up to {ItemMaxImageCount} images."
                };
            }

            var existingImagesById = existingImages.ToDictionary(img => img.Id);

            if (request.ExistingImageIds.Distinct().Count() != request.ExistingImageIds.Count
                || request.ExistingImageIds.Any(id => !existingImagesById.ContainsKey(id)))
            {
                return new SaveBlogPostResponseModel
                {
                    Status = BlogPostServiceStatus.InvalidImage,
                    ErrorMessage = "Invalid existing images."
                };
            }

            var expectedImageOrder = request.ExistingImageIds
                .Select(id => $"existing:{id}")
                .Concat(Enumerable.Range(0, request.Images.Count)
                    .Select(index => $"new:{index}"))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (request.ImageOrder.Count != expectedImageOrder.Count
                || !expectedImageOrder.SetEquals(request.ImageOrder))
            {
                return new SaveBlogPostResponseModel
                {
                    Status = BlogPostServiceStatus.InvalidImage,
                    ErrorMessage = "Invalid image order."
                };
            }

            var imagesToRemove = existingImages
                .Where(img => !request.ExistingImageIds.Contains(img.Id))
                .ToList();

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
                blogPost.Title = request.Title;
                blogPost.ShortText = request.ShortText;
                blogPost.FullText = request.FullText;

                foreach (Image image in imagesToRemove)
                {
                    this.imageRepository.Delete(image);
                }

                for (int i = 0; i < request.ImageOrder.Count; i++)
                {
                    string imageKey = request.ImageOrder[i];

                    if (imageKey.StartsWith("existing:", StringComparison.OrdinalIgnoreCase))
                    {
                        Guid imageId = Guid.Parse(imageKey.Substring("existing:".Length));

                        existingImagesById[imageId].DisplayOrder = i;
                    }
                    else
                    {
                        int newImageIndex = int.Parse(imageKey.Substring("new:".Length));

                        var image = new Image
                        {
                            Path = uploadedImagePaths[newImageIndex],
                            EntityType = ImageEntityType.BlogPost,
                            EntityId = blogPost.Id,
                            DisplayOrder = i
                        };

                        await this.imageRepository.AddAsync(image);
                    }
                }

                await this.blogPostRepository.SaveChangesAsync();
            }
            catch
            {
                await this.CleanupUploadedImagesAsync(uploadedImagePaths);

                return new SaveBlogPostResponseModel
                {
                    Status = BlogPostServiceStatus.PersistenceFailed
                };
            }

            await this.CleanupUploadedImagesAsync(imagesToRemove.Select(img => img.Path));

            return new SaveBlogPostResponseModel
            {
                Status = BlogPostServiceStatus.Success,
                BlogPostId = blogPost.Id
            };

        }

        public async Task<BlogPostServiceStatus> DeleteBlogPostAsync(Guid id, Guid userId)
        {
            if (!await this.CanManageBlogPostsAsync(userId))
            {
                return BlogPostServiceStatus.Forbidden;
            }

            BlogPost? blogPost = await this.blogPostRepository
                .All()
                .FirstOrDefaultAsync(bp => bp.Id == id);

            if (blogPost == null)
            {
                return BlogPostServiceStatus.BlogPostNotFound;
            }

            try
            {
                this.blogPostRepository.SoftDelete(blogPost);

                await this.blogPostRepository.SaveChangesAsync();

                return BlogPostServiceStatus.Success;
            }
            catch
            {
                return BlogPostServiceStatus.PersistenceFailed;
            }
        }

        public async Task<IEnumerable<GetAllBlogPostsResponseModel>> GetLatestBlogPostsAsync()
        {
            IQueryable<Image> images = this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.BlogPost
                           && img.DisplayOrder == 0);

            return await this.blogPostRepository
                .AllAsNoTracking()
                .OrderByDescending(bp => bp.DateAdded)
                .ThenBy(bp => bp.Id)
                .Take(3)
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