namespace TheWindCorner.Web.Infrastructure.Storage
{
    using Microsoft.AspNetCore.Hosting;

    using TheWindCorner.Services.Core.Data.Shared.Contracts;
    using TheWindCorner.Services.Core.Data.Shared.Enums;

    using static TheWindCorner.Common.InputValidationConstants.Image;

    public class LocalImageStorageService : IImageStorageService
    {
        private const string UploadUrlPrefix = "/images/uploads/";

        private readonly string uploadDirectory;

        private static readonly Dictionary<ImageStorageFolder, string> FolderNames =
            new()
            {
                { ImageStorageFolder.Item, "items" },
                { ImageStorageFolder.WantedItem, "wanted-items" },
                { ImageStorageFolder.Spot, "spots" },
                { ImageStorageFolder.Event, "events" },
                { ImageStorageFolder.BlogPost, "blog-posts" }
            };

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
                "uploads");
        }

        public async Task<string> UploadAsync(
            Stream content,
            string fileExtension,
            ImageStorageFolder folder)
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

            if (!FolderNames.TryGetValue(folder, out string? folderName))
            {
                throw new ArgumentException(
                    "Invalid image storage folder.", nameof(folder));
            }

            string targetDirectory = Path.Combine(
                this.uploadDirectory, folderName);

            Directory.CreateDirectory(targetDirectory);

            string fileName = $"{Guid.NewGuid():N}{extension}";
            string filePath = Path.Combine(targetDirectory, fileName);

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

                return $"{UploadUrlPrefix}{folderName}/{fileName}";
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

            string relativePath = imagePath[UploadUrlPrefix.Length..];

            string[] pathParts = relativePath.Split('/');

            if (pathParts.Length != 2)
            {
                throw new ArgumentException(
                    "The image path is invalid.", nameof(imagePath));
            }

            string folderName = pathParts[0];
            string fileName = pathParts[1];

            if (!FolderNames.ContainsValue(folderName) ||
                string.IsNullOrWhiteSpace(fileName) ||
                fileName.Contains('\\') ||
                Path.GetFileName(fileName) != fileName ||
                !Guid.TryParseExact(
                    Path.GetFileNameWithoutExtension(fileName),
                    "N",
                    out _) ||
                !AllowedExtensions.Contains(
                    Path.GetExtension(fileName).ToLowerInvariant()))
            {
                throw new ArgumentException(
                    "The image path is invalid.", nameof(imagePath));
            }

            string filePath = Path.Combine(
                this.uploadDirectory, folderName, fileName);

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            return Task.CompletedTask;
        }
    }
}