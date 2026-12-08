namespace TheWindCorner.Services.Core.Contracts
{
    using TheWindCorner.Services.Core.Data.Event.Response;


    public interface IEventService
    {
        Task<IEnumerable<GetAllEventsResponseModel>> GetAllEventsAsync();

        Task<GetEventDetailsResponseModel?> GetEventDetailsAsync(Guid id);

    }

}