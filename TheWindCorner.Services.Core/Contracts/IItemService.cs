namespace TheWindCorner.Services.Core.Contracts
{
    using TheWindCorner.Services.Core.Data.Item.Enums;
    using TheWindCorner.Services.Core.Data.Item.Request;
    using TheWindCorner.Services.Core.Data.Item.Response;

    public interface IItemService
    {
        Task<IEnumerable<GetAllItemsResponseModel>> GetAllItemsAsync(
            string? category = null);

        Task<GetItemDetailsResponseModel?> GetItemDetailsAsync(Guid id);

        Task<CreateItemResponseModel> CreateItemAsync(CreateItemRequestModel request);

        Task<GetItemForEditResponseModel> GetItemForEditAsync(Guid id, Guid userId);

        Task<EditItemResponseModel> EditItemAsync(EditItemRequestModel request);

        Task<ItemServiceStatus> DeleteItemAsync(Guid id, Guid userId, bool isPrivilegedUser);

        Task<ItemServiceStatus> MarkAsSoldAsync(Guid id, Guid userId);

    }
}