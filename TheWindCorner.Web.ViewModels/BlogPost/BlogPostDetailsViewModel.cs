namespace TheWindCorner.Web.ViewModels.BlogPost
{
    using TheWindCorner.Web.ViewModels.Shared;
    

    public class BlogPostDetailsViewModel
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = null!;

        public string ShortText { get; set; } = null!;

        public string FullText { get; set; } = null!;

        public string DateAdded { get; set; } = null!;

        public string AuthorUserName { get; set; } = null!;

        public ImageGalleryViewModel Gallery { get; set; } = new();

    }

}