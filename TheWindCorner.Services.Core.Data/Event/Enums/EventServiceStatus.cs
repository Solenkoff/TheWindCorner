namespace TheWindCorner.Services.Core.Data.Event.Enums
{

    public enum EventServiceStatus
    {
        Unknown = 0,
        Success = 1,
        InvalidRequest = 2,
        InvalidDates = 3,
        InvalidImage = 4,
        UserNotFound = 5,
        ImageUploadFailed = 6,
        PersistenceFailed = 7,
        EventNotFound = 8,
        Forbidden = 9,
        InvalidStatus = 10
    }

}