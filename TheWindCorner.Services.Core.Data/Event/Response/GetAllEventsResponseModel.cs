namespace TheWindCorner.Services.Core.Data.Event.Response
{
    public class GetAllEventsResponseModel
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = null!;

        public string ShortDescription { get; set; } = null!;

        public string Location { get; set; } = null!;

        public DateTime Start { get; set; }

        public DateTime End { get; set; }

        public string Status { get; set; } = null!;

        public string? ImagePath { get; set; }

    }

}