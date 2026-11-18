namespace TheWindCorner.Services.Core.Data.Item.Response
{
    using TheWindCorner.Services.Core.Data.Item.Enums;

    public class EditItemResponseModel
    {
        public ItemServiceStatus Status { get; set; }

        public string? ErrorMessage { get; set; }

    }

}