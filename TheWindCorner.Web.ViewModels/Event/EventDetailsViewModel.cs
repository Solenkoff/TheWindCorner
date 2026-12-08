namespace TheWindCorner.Web.ViewModels.Event
{
    using TheWindCorner.Web.ViewModels.Shared;


    public class EventDetailsViewModel
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = null!;

        public string ShortDescription { get; set; } = null!;

        public string FullDescription { get; set; } = null!;

        public string Location { get; set; } = null!;

        public DateTime Start { get; set; }

        public DateTime End { get; set; }

        public string Status { get; set; } = null!;

        public ImageGalleryViewModel Gallery { get; set; } = new();

    }

}