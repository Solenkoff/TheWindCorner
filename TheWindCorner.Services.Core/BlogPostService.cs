namespace TheWindCorner.Services.Core
{
    using Microsoft.EntityFrameworkCore;

    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Repositories.Interfaces;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.BlogPost.Response;

    public class BlogPostService : IBlogPostService
    {
        private readonly IRepository<BlogPost, Guid> blogPostRepository;
        private readonly IRepository<Image, Guid> imageRepository;

        public BlogPostService(
            IRepository<BlogPost, Guid> blogPostRepository,
            IRepository<Image, Guid> imageRepository)
        {
            this.blogPostRepository = blogPostRepository;
            this.imageRepository = imageRepository;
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


    }
}