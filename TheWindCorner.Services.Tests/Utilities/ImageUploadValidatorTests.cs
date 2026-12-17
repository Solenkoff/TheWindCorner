namespace TheWindCorner.Services.Tests.Utilities
{
    using Moq;
    using NUnit.Framework;

    using TheWindCorner.Services.Core.Data.Shared.Request;
    using TheWindCorner.Services.Core.Data.Shared.Utilities;

    using static TheWindCorner.Common.InputValidationConstants.Image;
    using static TheWindCorner.Common.InputValidationMessages.Image;

    [TestFixture]
    public class ImageUploadValidatorTests
    {
        private static byte[] Jpeg() => new byte[] { 0xFF, 0xD8, 0xFF };
        private static byte[] Png() => new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        private static byte[] WebP() => new byte[] { 0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50 };

        private static ImageUploadRequestModel Request(Stream stream, string name = "image.jpg", long? length = null)
            => new() { FileName = name, Content = stream, Length = length ?? stream.Length };


        [Test]
        public void Validate_NullCollection_ReturnsInvalid()
        {
            var result = ImageUploadValidator.Validate(null!);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.ErrorMessage, Is.EqualTo(InvalidImageMessage));
        }

        [Test]
        public void Validate_EmptyCollection_ReturnsValid()
        {
            var result = ImageUploadValidator.Validate(Array.Empty<ImageUploadRequestModel>());
            Assert.That(result.IsValid, Is.True);
        }

        [TestCase("image.jpg")]
        [TestCase("image.jpeg")]
        [TestCase("image.JPG")]
        [TestCase("image.png")]
        [TestCase("image.PNG")]
        [TestCase("image.webp")]
        [TestCase("image.WEBP")]
        public void Validate_SupportedSignatureAndExtension_ReturnsValid(string name)
        {
            // Arrange
            byte[] bytes = Path.GetExtension(name).ToLowerInvariant() switch
            {
                ".png" => Png(),
                ".webp" => WebP(),
                _ => Jpeg()
            };
            using var stream = new MemoryStream(bytes);
            // Act
            var result = ImageUploadValidator.Validate(new[] { Request(stream, name) });
            // Assert
            Assert.That(result.IsValid, Is.True);
        }

        [TestCase(5, true)]
        [TestCase(6, false)]
        public void Validate_ImageCount_EnforcesLimit(int count, bool expected)
        {
            using var stream = new MemoryStream(Jpeg());
            var images = Enumerable.Range(0, count).Select(i => Request(stream, $"image{i}.jpg")).ToArray();
            var result = ImageUploadValidator.Validate(images);

            Assert.That(result.IsValid, Is.EqualTo(expected));
            if (!expected)Assert
                    .That(result.ErrorMessage, Is.EqualTo(string.Format(MaxImageCountMessage, ItemMaxImageCount)));
        }

        [Test]
        public void Validate_NullImage_ReturnsInvalid()
        {
            var result = ImageUploadValidator.Validate(new ImageUploadRequestModel[] { null! });
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.ErrorMessage, Is.EqualTo(InvalidImageMessage));
        }

        [Test]
        public void Validate_NullContent_ReturnsInvalid()
        {
            var result = ImageUploadValidator.Validate(new[] { new ImageUploadRequestModel { FileName = "image.jpg", Length = 3, Content = null! } });
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.ErrorMessage, Is.EqualTo(InvalidImageMessage));
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void Validate_UnsupportedStream_ReturnsInvalid(bool canRead, bool canSeek)
        {
            var stream = new Mock<Stream>();
            stream.SetupGet(s => s.CanRead).Returns(canRead);
            stream.SetupGet(s => s.CanSeek).Returns(canSeek);
            var result = ImageUploadValidator.Validate(new[] { Request(stream.Object, length: 3) });

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.ErrorMessage, Is.EqualTo(InvalidImageMessage));
        }

        [TestCase(0L)]
        [TestCase(-1L)]
        [TestCase(4L)]
        public void Validate_InvalidDeclaredLength_ReturnsInvalid(long length)
        {
            using var stream = new MemoryStream(Jpeg());
            var result = ImageUploadValidator.Validate(new[] { Request(stream, length: length) });
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.ErrorMessage, Is.EqualTo(string.Format(MaxFileSizeMessage, MaxFileSize / (1024 * 1024))));
        }

        [TestCase(0, true)]
        [TestCase(1, false)]
        public void Validate_FileSize_EnforcesLimit(int extraBytes, bool expected)
        {
            byte[] bytes = new byte[checked((int)MaxFileSize + extraBytes)];
            Jpeg().CopyTo(bytes, 0);
            using var stream = new MemoryStream(bytes);
            var result = ImageUploadValidator.Validate(new[] { Request(stream) });

            Assert.That(result.IsValid, Is.EqualTo(expected));
            if (!expected)Assert
                    .That(result.ErrorMessage, Is.EqualTo(string.Format(MaxFileSizeMessage, MaxFileSize / (1024 * 1024))));
        }

        [TestCase("image.gif")]
        [TestCase("image.heic")]
        [TestCase("image.exe")]
        [TestCase("image")]
        public void Validate_UnsupportedExtension_ReturnsInvalid(string name)
        {
            using var stream = new MemoryStream(Jpeg());
            var result = ImageUploadValidator.Validate(new[] { Request(stream, name) });
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.ErrorMessage, Is.EqualTo(InvalidImageFormatMessage));
        }

        [TestCase("image.jpg", 2)]
        [TestCase("image.png", 7)]
        [TestCase("image.webp", 11)]
        public void Validate_TruncatedSignature_ReturnsInvalid(string name, int length)
        {
            byte[] bytes = name.EndsWith(".png") ? Png() : name.EndsWith(".webp") ? WebP() : Jpeg();
            using var stream = new MemoryStream(bytes.Take(length).ToArray());
            var result = ImageUploadValidator.Validate(new[] { Request(stream, name) });

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.ErrorMessage, Is.EqualTo(InvalidImageMessage));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Validate_PreservesOriginalStreamPosition(bool valid)
        {
            using var stream = new MemoryStream(valid ? Jpeg() : new byte[12]);
            stream.Position = 2;
            var result = ImageUploadValidator.Validate(new[] { Request(stream) });

            Assert.That(result.IsValid, Is.EqualTo(valid));
            Assert.That(stream.Position, Is.EqualTo(2));
        }

        [Test]
        public void Validate_CollectionWithInvalidImage_ReturnsInvalid()
        {
            using var valid = new MemoryStream(Jpeg());
            using var invalid = new MemoryStream(new byte[12]);
            var result = ImageUploadValidator.Validate(new[] { Request(valid), Request(invalid) });

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.ErrorMessage, Is.EqualTo(InvalidImageMessage));
        }


    }
}
