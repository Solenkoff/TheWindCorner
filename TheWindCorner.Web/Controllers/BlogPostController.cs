namespace TheWindCorner.Web.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    using TheWindCorner.Web.ViewModels.Shared;
    using TheWindCorner.Web.ViewModels.BlogPost;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.BlogPost.Response;

    public class BlogPostController : BaseController
    {
        private readonly IBlogPostService blogPostService;

        public BlogPostController(IBlogPostService blogPostService)
        {
            this.blogPostService = blogPostService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var blogPosts = await this.blogPostService.GetAllBlogPostsAsync();

            IEnumerable<BlogPostCardViewModel> model = blogPosts
                .Select(bp => new BlogPostCardViewModel
                {
                    Id = bp.Id,
                    Title = bp.Title,
                    ShortText = bp.ShortText,
                    DateAdded = bp.DateAdded.ToString("dd.MM.yyyy"),
                    ImagePath = bp.ImagePath ?? "/images/no-image-provided.png"
                })
                .ToList();

            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Details(Guid id)
        {
            GetBlogPostDetailsResponseModel? blogPost =
                await this.blogPostService.GetBlogPostDetailsAsync(id);

            if (blogPost == null)
            {
                return NotFound();
            }

            var model = new BlogPostDetailsViewModel
            {
                Id = blogPost.Id,
                Title = blogPost.Title,
                ShortText = blogPost.ShortText,
                FullText = blogPost.FullText,
                DateAdded = blogPost.DateAdded.ToString("dd.MM.yyyy"),
                AuthorUserName = blogPost.AuthorUserName,

                Gallery = new ImageGalleryViewModel
                {
                    ImagePaths = blogPost.ImagePaths,
                    AltText = blogPost.Title,
                    IsPortrait = false
                }
            };

            return View(model);
        }


    }
}