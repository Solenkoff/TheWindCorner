namespace TheWindCorner.Services.Core.Data.Item.Response
{

    public class GetItemDetailsResponseModel
    {
        public Guid Id { get; set; }

        public string Category { get; set; } = null!;

        public string ItemType { get; set; } = null!;

        public string Title { get; set; } = null!;

        public string? Brand { get; set; }

        public string? Model { get; set; }

        public string? Size { get; set; }

        public int? Year { get; set; }

        public decimal Price { get; set; }

        public string Description { get; set; } = null!;

        public DateTime DateAdded { get; set; }

        public bool IsSold { get; set; }

        public Guid CreatedById { get; set; }

        public string SellerUserName { get; set; } = null!;

        public string? SellerProfileImagePath { get; set; }

        public IEnumerable<string> ImagePaths { get; set; }
            = new List<string>();

    }

}