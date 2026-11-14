namespace TheWindCorner.Web.Infrastructure.Storage
{
    using Microsoft.AspNetCore.Hosting;

    using TheWindCorner.Services.Core.Data.Shared.Contracts;

    using static TheWindCorner.Common.InputValidationConstants.Image;

    public class LocalImageStorageService : IImageStorageService
    {
        private const string UploadUrlPrefix = "/images/uploads/items/";

        private readonly string uploadDirectory;

        public LocalImageStorageService(IWebHostEnvironment environment)
        {
            if (string.IsNullOrWhiteSpace(environment.WebRootPath))
            {
                throw new InvalidOperationException(
                    "The web root directory is not configured.");
            }

            this.uploadDirectory = Path.Combine(
                environment.WebRootPath,
                "images",
                "uploads",
                "items");
        }

        public async Task<string> UploadAsync(
            Stream content,
            string fileExtension)
        {
            if (content == null || !content.CanRead)
            {
                throw new ArgumentException(
                    "The image stream is not readable.", nameof(content));
            }

            string extension = fileExtension.Trim().ToLowerInvariant();

            if (!AllowedExtensions.Contains(extension))
            {
                throw new ArgumentException(
                    "The image extension is not supported.",
                    nameof(fileExtension));
            }

            Directory.CreateDirectory(this.uploadDirectory);

            string fileName = $"{Guid.NewGuid():N}{extension}";
            string filePath = Path.Combine(this.uploadDirectory, fileName);

            try
            {
                if (content.CanSeek)
                {
                    content.Position = 0;
                }

                await using FileStream fileStream = new(
                    filePath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 81920,
                    useAsync: true);

                await content.CopyToAsync(fileStream);

                return $"{UploadUrlPrefix}{fileName}";
            }
            catch
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }

                throw;
            }
        }

        public Task DeleteAsync(string imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath) ||
                !imagePath.StartsWith(
                    UploadUrlPrefix,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    "The image path is not a valid local upload path.",
                    nameof(imagePath));
            }

            string fileName = imagePath[UploadUrlPrefix.Length..];

            if (string.IsNullOrWhiteSpace(fileName) ||
                Path.GetFileName(fileName) != fileName)
            {
                throw new ArgumentException(
                    "The image path is invalid.", nameof(imagePath));
            }

            string filePath = Path.Combine(
                this.uploadDirectory, fileName);

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            return Task.CompletedTask;
        }
    }
}