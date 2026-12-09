namespace TheWindCorner.Services.Core.Data.Event.Response
{
    using TheWindCorner.Services.Core.Data.Event.Enums;
    using TheWindCorner.Services.Core.Data.Item.Response;

    public class GetEventForEditResponseModel
    {
        public EventServiceStatus Status { get; set; }

        public Guid Id { get; set; }

        public string Title { get; set; } = null!;

        public string ShortDescription { get; set; } = null!;

        public string FullDescription { get; set; } = null!;

        public string Location { get; set; } = null!;

        public DateTime Start { get; set; }

        public DateTime End { get; set; }

        public List<ItemImageResponseModel> Images
        { get; set; } = new();

    }

}