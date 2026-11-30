namespace TheWindCorner.Services.Core.Contracts
{
    using TheWindCorner.Services.Core.Data.WantedItem.Request;
    using TheWindCorner.Services.Core.Data.WantedItem.Response;
    using TheWindCorner.Services.Core.Data.WantedItem.Enums;


    public interface IWantedItemService
    {
        Task<IEnumerable<GetAllWantedItemsResponseModel>> GetAllWantedItemsAsync();

        Task<GetWantedItemDetailsResponseModel?> GetWantedItemDetailsAsync(Guid id);

        Task<CreateWantedItemResponseModel> CreateWantedItemAsync(CreateWantedItemRequestModel request);

        Task<GetWantedItemForEditResponseModel> GetWantedItemForEditAsync(Guid id, Guid userId);

        Task<EditWantedItemResponseModel> EditWantedItemAsync(EditWantedItemRequestModel request);

        Task<WantedItemServiceStatus> DeleteWantedItemAsync(
            Guid id,
            Guid userId,
            bool isPrivilegedUser);

        Task<WantedItemServiceStatus> MarkAsFulfilledAsync(Guid id, Guid userId);


    }

}