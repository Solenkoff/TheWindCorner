namespace TheWindCorner.Services.Core.Data.Item.Response
{
    using TheWindCorner.Services.Core.Data.Item.Enums;


    public class CreateItemResponseModel
    {
        public ItemServiceStatus Status { get; set; }

        public Guid? ItemId { get; set; }

        public string? ErrorMessage { get; set; }
    }

}