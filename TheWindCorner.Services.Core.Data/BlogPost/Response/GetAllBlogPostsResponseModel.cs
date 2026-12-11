namespace TheWindCorner.Services.Core.Data.BlogPost.Response
{
    public class GetAllBlogPostsResponseModel
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = null!;

        public string ShortText { get; set; } = null!;

        public DateTime DateAdded { get; set; }

        public string? ImagePath { get; set; }

    }

}