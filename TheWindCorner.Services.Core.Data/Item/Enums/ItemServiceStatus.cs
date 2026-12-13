namespace TheWindCorner.Services.Core.Data.Item.Enums
{
    public enum ItemServiceStatus
    {
        Unknown = 0,
        Success = 1,
        InvalidRequest = 2,
        InvalidCategory = 3,
        InvalidItemType = 4,
        InvalidImage = 5,
        UserNotFound = 6,
        ImageUploadFailed = 7,
        PersistenceFailed = 8,
        ItemNotFound = 9,
        Forbidden = 10,
        ItemSold = 11,
        AlreadyFavorited = 12
    }

}