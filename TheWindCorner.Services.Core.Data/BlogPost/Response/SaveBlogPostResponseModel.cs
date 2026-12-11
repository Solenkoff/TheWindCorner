namespace TheWindCorner.Services.Core.Data.BlogPost.Response
{
    using TheWindCorner.Services.Core.Data.BlogPost.Enums;

    public class SaveBlogPostResponseModel
    {
        public BlogPostServiceStatus Status { get; set; }

        public Guid? BlogPostId { get; set; }

        public string? ErrorMessage { get; set; }

    }

}