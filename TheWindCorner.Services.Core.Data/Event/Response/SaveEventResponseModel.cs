namespace TheWindCorner.Services.Core.Data.Event.Response
{
    using TheWindCorner.Services.Core.Data.Event.Enums;


    public class SaveEventResponseModel
    {
        public EventServiceStatus Status { get; set; }

        public Guid? EventId { get; set; }

        public string? ErrorMessage { get; set; }
    }

}