namespace TheWindCorner.Web.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Web.ViewModels.BlogPost;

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


    }
}