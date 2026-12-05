namespace TheWindCorner.Services.Core.Contracts
{
    using TheWindCorner.Services.Core.Data.WantedItem.Request;
    using TheWindCorner.Services.Core.Data.WantedItem.Response;
    using TheWindCorner.Services.Core.Data.WantedItem.Enums;
    using TheWindCorner.Services.Core.Data.Shared.Response;

    using static TheWindCorner.Common.PaginationConstants;

    public interface IWantedItemService
    {
        Task<PagedResult<GetAllWantedItemsResponseModel>> GetAllWantedItemsAsync(int page = DefaultPage);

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