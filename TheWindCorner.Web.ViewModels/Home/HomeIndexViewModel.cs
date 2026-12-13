namespace TheWindCorner.Web.ViewModels.Home
{
    using TheWindCorner.Web.ViewModels.Item;
    using TheWindCorner.Web.ViewModels.BlogPost;


    public class HomeIndexViewModel
    {
        public IEnumerable<ItemCardViewModel> LatestItems { get; set; } = 
            new List<ItemCardViewModel>();

        public IEnumerable<BlogPostCardViewModel> LatestBlogPosts { get; set; } = 
            new List<BlogPostCardViewModel>();

    }

}