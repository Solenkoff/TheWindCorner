namespace TheWindCorner.Services.Core.Contracts
{
    using TheWindCorner.Services.Core.Data.BlogPost.Enums;
    using TheWindCorner.Services.Core.Data.BlogPost.Request;
    using TheWindCorner.Services.Core.Data.BlogPost.Response;


    public interface IBlogPostService
    {

        Task<IEnumerable<GetAllBlogPostsResponseModel>> GetAllBlogPostsAsync();

        Task<GetBlogPostDetailsResponseModel?> GetBlogPostDetailsAsync(Guid id);

        Task<SaveBlogPostResponseModel> CreateBlogPostAsync(SaveBlogPostRequestModel request);

        Task<GetBlogPostForEditResponseModel> GetBlogPostForEditAsync(Guid id, Guid userId);

        Task<SaveBlogPostResponseModel> EditBlogPostAsync(SaveBlogPostRequestModel request);

        Task<BlogPostServiceStatus> DeleteBlogPostAsync(Guid id, Guid userId);

        Task<IEnumerable<GetAllBlogPostsResponseModel>> GetLatestBlogPostsAsync();


    }

}