namespace TheWindCorner.Services.Core.Data.Shared.Contracts
{
    public interface IImageStorageService
    {
        Task<string> UploadAsync(
            Stream content,
            string fileExtension);

        Task DeleteAsync(string imagePath);
    }
}