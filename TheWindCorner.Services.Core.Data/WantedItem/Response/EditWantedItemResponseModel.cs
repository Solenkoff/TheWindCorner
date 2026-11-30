namespace TheWindCorner.Services.Core.Data.WantedItem.Response
{
    using TheWindCorner.Services.Core.Data.WantedItem.Enums;


    public class EditWantedItemResponseModel
    {
        public WantedItemServiceStatus Status { get; set; }

        public string? ErrorMessage { get; set; }

    }

}