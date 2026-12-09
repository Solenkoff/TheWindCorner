namespace TheWindCorner.Services.Core.Contracts
{
    using TheWindCorner.Services.Core.Data.Event.Enums;
    using TheWindCorner.Services.Core.Data.Event.Request;
    using TheWindCorner.Services.Core.Data.Event.Response;

    public interface IEventService
    {
        Task<IEnumerable<GetAllEventsResponseModel>> GetAllEventsAsync();

        Task<GetEventDetailsResponseModel?> GetEventDetailsAsync(Guid id);

        Task<SaveEventResponseModel> CreateEventAsync(SaveEventRequestModel request);

        Task<GetEventForEditResponseModel> GetEventForEditAsync(Guid id, Guid userId);

        Task<SaveEventResponseModel> EditEventAsync(SaveEventRequestModel request);

        Task<EventServiceStatus> DeleteEventAsync(Guid id, Guid userId);

        Task<EventServiceStatus> CancelEventAsync(Guid id, Guid userId);

    }

}