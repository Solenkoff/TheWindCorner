

namespace TheWindCorner.Web.Controllers
{

    using Microsoft.AspNetCore.Authorization;

    using Microsoft.AspNetCore.Mvc;

    using TheWindCorner.Web.ViewModels.Home;
    using TheWindCorner.Web.ViewModels.Item;
    using TheWindCorner.Web.ViewModels.BlogPost;
    using TheWindCorner.Services.Core.Contracts;

    public class HomeController : Controller
    {
        private readonly IItemService itemService;
        private readonly IBlogPostService blogPostService;

        public HomeController(
            IItemService itemService,
            IBlogPostService blogPostService)
        {
            this.itemService = itemService;
            this.blogPostService = blogPostService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var latestItems = await this.itemService.GetLatestItemsAsync();
            var latestBlogPosts = await this.blogPostService.GetLatestBlogPostsAsync();

            var viewModel = new HomeIndexViewModel
            {
                LatestItems = latestItems.Select(i => new ItemCardViewModel
                {
                    Id = i.Id,
                    Title = i.Title,
                    Price = i.Price.ToString("F0"),
                    DateAdded = i.DateAdded.ToString("dd.MM.yyyy"),
                    IsSold = i.IsSold,
                    ImagePath = string.IsNullOrWhiteSpace(i.ImagePath)
                        ? "/images/no-image-provided.png" : i.ImagePath
                }).ToList(),
                LatestBlogPosts = latestBlogPosts.Select(bp => new BlogPostCardViewModel
                {
                    Id = bp.Id,
                    Title = bp.Title,
                    ShortText = bp.ShortText,
                    DateAdded = bp.DateAdded.ToString("dd.MM.yyyy"),
                    ImagePath = string.IsNullOrWhiteSpace(bp.ImagePath)
                        ? "/images/no-image-provided.png" : bp.ImagePath
                }).ToList()
            };

            return View(viewModel);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult About()
        {
            return View();
        }

    }

}
