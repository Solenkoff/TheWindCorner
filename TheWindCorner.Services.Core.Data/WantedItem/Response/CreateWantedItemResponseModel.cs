namespace TheWindCorner.Services.Core.Data.WantedItem.Response
{
    using TheWindCorner.Services.Core.Data.WantedItem.Enums;


    public class CreateWantedItemResponseModel
    {
        public WantedItemServiceStatus Status { get; set; }

        public Guid? WantedItemId { get; set; }

        public string? ErrorMessage { get; set; }

    }

}