namespace TheWindCorner.Web.ViewModels.BlogPost
{
    public class BlogPostCardViewModel
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = null!;

        public string ShortText { get; set; } = null!;

        public string DateAdded { get; set; } = null!;

        public string ImagePath { get; set; } = null!;

    }

}