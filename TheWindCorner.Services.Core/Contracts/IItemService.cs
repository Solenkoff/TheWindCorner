namespace TheWindCorner.Services.Core.Contracts
{
    using TheWindCorner.Services.Core.Data.Item.Response;
    using TheWindCorner.Services.Core.Data.Item.Request;

    public interface IItemService
    {
        Task<IEnumerable<GetAllItemsResponseModel>> GetAllItemsAsync(
            string? category = null);

        Task<GetItemDetailsResponseModel?> GetItemDetailsAsync(Guid id);

        Task<CreateItemResponseModel> CreateItemAsync(CreateItemRequestModel request);

        Task<GetItemForEditResponseModel> GetItemForEditAsync(Guid id, Guid userId);

        Task<EditItemResponseModel> EditItemAsync(EditItemRequestModel request);

    }
}