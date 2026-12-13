namespace TheWindCorner.Services.Core.Contracts
{
    using TheWindCorner.Services.Core.Data.Item.Enums;
    using TheWindCorner.Services.Core.Data.Item.Request;
    using TheWindCorner.Services.Core.Data.Item.Response;
    using TheWindCorner.Services.Core.Data.Shared.Response;

    using static TheWindCorner.Common.PaginationConstants;

    public interface IItemService
    {
        Task<PagedResult<GetAllItemsResponseModel>> GetAllItemsAsync(
            string? category = null, 
            int page = DefaultPage);

        Task<GetItemDetailsResponseModel?> GetItemDetailsAsync(Guid id);

        Task<CreateItemResponseModel> CreateItemAsync(CreateItemRequestModel request);

        Task<GetItemForEditResponseModel> GetItemForEditAsync(Guid id, Guid userId);

        Task<EditItemResponseModel> EditItemAsync(EditItemRequestModel request);

        Task<ItemServiceStatus> DeleteItemAsync(Guid id, Guid userId, bool isPrivilegedUser);

        Task<ItemServiceStatus> MarkAsSoldAsync(Guid id, Guid userId);

        Task<ContactSellerResponseModel> GetContactSellerAsync(Guid itemId, Guid userId);

        Task<ItemServiceStatus> ContactSellerAsync(ContactSellerRequestModel request);

        Task<bool> IsItemFavoritedAsync(Guid itemId, Guid userId);

        Task<ItemServiceStatus> AddToFavoritesAsync(Guid itemId, Guid userId);

        Task<ItemServiceStatus> RemoveFromFavoritesAsync(Guid itemId, Guid userId);

        Task<PagedResult<GetAllItemsResponseModel>> GetFavoriteItemsAsync(Guid userId, int page = DefaultPage);

        Task<IEnumerable<GetAllItemsResponseModel>> GetLatestItemsAsync();

    }
}