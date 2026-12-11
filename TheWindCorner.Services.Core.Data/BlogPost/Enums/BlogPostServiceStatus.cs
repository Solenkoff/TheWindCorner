namespace TheWindCorner.Services.Core.Data.BlogPost.Enums
{

    public enum BlogPostServiceStatus
    {
        Unknown = 0,
        Success = 1,
        InvalidRequest = 2,
        InvalidImage = 3,
        ImageUploadFailed = 4,
        PersistenceFailed = 5,
        BlogPostNotFound = 6,
        Forbidden = 7
    }

}