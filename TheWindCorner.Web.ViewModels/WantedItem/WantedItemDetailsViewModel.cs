namespace TheWindCorner.Web.ViewModels.WantedItem
{
    using TheWindCorner.Web.ViewModels.Shared;

    public class WantedItemDetailsViewModel
    {
        public Guid Id { get; set; }

        public string Category { get; set; } = null!;

        public string Title { get; set; } = null!;

        public string Description { get; set; } = null!;

        public string DateAdded { get; set; } = null!;

        public bool IsFulfilled { get; set; }

        public bool IsOwner { get; set; }

        public string AuthorUserName { get; set; } = null!;

        public string? AuthorProfileImagePath { get; set; }

        public ImageGalleryViewModel Gallery { get; set; } = new();

    }

}