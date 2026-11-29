namespace TheWindCorner.Services.Core.Data.WantedItem.Enums
{
    public enum WantedItemServiceStatus
    {
        Unknown = 0,
        Success = 1,
        InvalidRequest = 2,
        InvalidCategory = 3,
        InvalidImage = 4,
        UserNotFound = 5,
        ImageUploadFailed = 6,
        PersistenceFailed = 7,
        WantedItemNotFound = 8,
        Forbidden = 9
    }

}