namespace TheWindCorner.Services.Core.Data.WantedItem.Response
{
    using TheWindCorner.Services.Core.Data.WantedItem.Enums;
    using TheWindCorner.Services.Core.Data.Item.Response;

    public class GetWantedItemForEditResponseModel
    {
        public WantedItemServiceStatus Status { get; set; }

        public Guid Id { get; set; }

        public string Category { get; set; } = null!;

        public string Title { get; set; } = null!;

        public string Description { get; set; } = null!;

        public List<ItemImageResponseModel> Images { get; set; } = new();

    }

}