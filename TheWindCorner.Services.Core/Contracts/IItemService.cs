namespace TheWindCorner.Services.Core.Contracts
{
    using TheWindCorner.Services.Core.Data.Item.Response;

    public interface IItemService
    {
        Task<IEnumerable<GetAllItemsResponseModel>> GetAllItemsAsync(
            string? category = null);

        Task<GetItemDetailsResponseModel?> GetItemDetailsAsync(Guid id);

    }
}