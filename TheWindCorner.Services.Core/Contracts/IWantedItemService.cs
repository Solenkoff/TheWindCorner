namespace TheWindCorner.Services.Core.Contracts
{
    using TheWindCorner.Services.Core.Data.WantedItem.Response;

    public interface IWantedItemService
    {
        Task<IEnumerable<GetAllWantedItemsResponseModel>> GetAllWantedItemsAsync();

        Task<GetWantedItemDetailsResponseModel?> GetWantedItemDetailsAsync(Guid id);

    }

}