namespace TheWindCorner.Services.Core.Data.Item.Response
{
    using TheWindCorner.Services.Core.Data.Item.Enums;

    public class ContactSellerResponseModel
    {
        public ItemServiceStatus Status { get; set; }

        public Guid ItemId { get; set; }

        public string SellerUserName { get; set; } = null!;

        public string Subject { get; set; } = null!;

    }

}