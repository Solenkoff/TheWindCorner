namespace TheWindCorner.Web.ViewModels.Event
{

    public class EventCardViewModel
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = null!;

        public string ShortDescription { get; set; } = null!;

        public string Location { get; set; } = null!;

        public DateTime Start { get; set; }

        public DateTime End { get; set; }

        public string Status { get; set; } = null!;

        public string ImagePath { get; set; } = null!;

    }

}