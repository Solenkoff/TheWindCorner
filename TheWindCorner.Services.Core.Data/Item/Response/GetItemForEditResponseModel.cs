namespace TheWindCorner.Services.Core.Data.Item.Response
{
    using TheWindCorner.Services.Core.Data.Item.Enums;


    public class GetItemForEditResponseModel
    {
        public ItemServiceStatus Status { get; set; }

        public Guid Id { get; set; }

        public string Category { get; set; } = null!;

        public string ItemType { get; set; } = null!;

        public string Title { get; set; } = null!;

        public string? Brand { get; set; }

        public string? Model { get; set; }

        public string? Size { get; set; }

        public int? Year { get; set; }

        public int Price { get; set; }

        public string Description { get; set; } = null!;

        public List<ItemImageResponseModel> Images { get; set; } = new();

    }

}