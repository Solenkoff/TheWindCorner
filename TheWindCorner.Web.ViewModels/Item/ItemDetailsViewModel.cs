namespace TheWindCorner.Web.ViewModels.Item
{
    using TheWindCorner.Web.ViewModels.Shared;


    public class ItemDetailsViewModel
    {
        public Guid Id { get; set; }

        public string Category { get; set; } = null!;

        public string ItemType { get; set; } = null!;

        public string Title { get; set; } = null!;

        public string Brand { get; set; } = null!;

        public string Model { get; set; } = null!;

        public string Size { get; set; } = null!;

        public string Year { get; set; } = null!;

        public string Price { get; set; } = null!;

        public string Description { get; set; } = null!;

        public string DateAdded { get; set; } = null!;

        public bool IsSold { get; set; }

        public Guid CreatedById { get; set; }

        public string SellerUserName { get; set; } = null!;

        public string? SellerProfileImagePath { get; set; }

        public bool IsOwner { get; set; }

        public bool IsFavorited { get; set; }

        public ImageGalleryViewModel Gallery { get; set; } = new();

    }

}