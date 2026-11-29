namespace TheWindCorner.Services.Core.Data.Shared.Contracts
{
    using TheWindCorner.Services.Core.Data.Shared.Enums;

    public interface IImageStorageService
    {
        Task<string> UploadAsync(
            Stream content,
            string fileExtension,
            ImageStorageFolder folder);

        Task DeleteAsync(string imagePath);

    }

}