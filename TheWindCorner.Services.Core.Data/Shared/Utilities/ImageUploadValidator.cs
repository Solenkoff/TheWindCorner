namespace TheWindCorner.Services.Core.Data.Shared.Utilities
{
    using System.IO;
    using System.Linq;

    using TheWindCorner.Services.Core.Data.Shared.Request;
    using TheWindCorner.Services.Core.Data.Shared.Response;

    using static TheWindCorner.Common.InputValidationConstants.Image;
    using static TheWindCorner.Common.InputValidationMessages.Image;

    public static class ImageUploadValidator
    {
        public static ImageUploadValidationResult Validate(
            IReadOnlyCollection<ImageUploadRequestModel> images)
        {
            if (images == null)
            {
                return Invalid(InvalidImageMessage);
            }

            if (images.Count > ItemMaxImageCount)
            {
                return Invalid(string.Format(
                    MaxImageCountMessage, ItemMaxImageCount));
            }

            foreach (ImageUploadRequestModel image in images)
            {
                if (image == null ||
                    image.Content == null ||
                    !image.Content.CanRead ||
                    !image.Content.CanSeek)
                {
                    return Invalid(InvalidImageMessage);
                }

                if (image.Length <= 0 ||
                    image.Length > MaxFileSize ||
                    image.Content.Length != image.Length)
                {
                    return Invalid(string.Format(
                        MaxFileSizeMessage,
                        MaxFileSize / (1024 * 1024)));
                }

                string extension = Path.GetExtension(image.FileName);

                if (!AllowedExtensions.Contains(
                    extension, StringComparer.OrdinalIgnoreCase))
                {
                    return Invalid(InvalidImageFormatMessage);
                }

                if (!HasValidSignature(image))
                {
                    return Invalid(InvalidImageMessage);
                }
            }

            return new ImageUploadValidationResult
            {
                IsValid = true
            };
        }

        private static bool HasValidSignature(
            ImageUploadRequestModel image)
        {
            Stream stream = image.Content;
            long originalPosition = stream.Position;

            try
            {
                stream.Position = 0;

                byte[] header = new byte[12];
                int bytesRead = 0;

                while (bytesRead < header.Length)
                {
                    int read = stream.Read(
                        header, bytesRead, header.Length - bytesRead);

                    if (read == 0)
                    {
                        break;
                    }

                    bytesRead += read;
                }

                bool isJpeg =
                    bytesRead >= 3 &&
                    header[0] == 0xFF &&
                    header[1] == 0xD8 &&
                    header[2] == 0xFF;

                bool isPng =
                    bytesRead >= 8 &&
                    header[0] == 0x89 &&
                    header[1] == 0x50 &&
                    header[2] == 0x4E &&
                    header[3] == 0x47 &&
                    header[4] == 0x0D &&
                    header[5] == 0x0A &&
                    header[6] == 0x1A &&
                    header[7] == 0x0A;

                bool isWebP =
                    bytesRead >= 12 &&
                    header[0] == 0x52 &&
                    header[1] == 0x49 &&
                    header[2] == 0x46 &&
                    header[3] == 0x46 &&
                    header[8] == 0x57 &&
                    header[9] == 0x45 &&
                    header[10] == 0x42 &&
                    header[11] == 0x50;

                return isJpeg || isPng || isWebP;
            }
            finally
            {
                stream.Position = originalPosition;
            }
        }

        private static ImageUploadValidationResult Invalid(
            string message)
        {
            return new ImageUploadValidationResult
            {
                IsValid = false,
                ErrorMessage = message
            };
        }
    }
}