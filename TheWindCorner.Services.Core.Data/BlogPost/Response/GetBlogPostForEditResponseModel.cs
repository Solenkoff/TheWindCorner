namespace TheWindCorner.Services.Core.Data.BlogPost.Response
{
    using TheWindCorner.Services.Core.Data.BlogPost.Enums;
    using TheWindCorner.Services.Core.Data.Item.Response;


    public class GetBlogPostForEditResponseModel
    {
        public BlogPostServiceStatus Status { get; set; }

        public Guid Id { get; set; }

        public string Title { get; set; } = null!;

        public string ShortText { get; set; } = null!;

        public string FullText { get; set; } = null!;

        public List<ItemImageResponseModel> Images { get; set; } = new();

    }

}