namespace TheWindCorner.Services.Core.Data.BlogPost.Response
{
    public class GetBlogPostDetailsResponseModel
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = null!;

        public string ShortText { get; set; } = null!;

        public string FullText { get; set; } = null!;

        public DateTime DateAdded { get; set; }

        public string AuthorUserName { get; set; } = null!;

        public List<string> ImagePaths { get; set; } = new();

    }

}