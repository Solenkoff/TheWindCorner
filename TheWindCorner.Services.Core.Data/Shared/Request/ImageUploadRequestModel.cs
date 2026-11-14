namespace TheWindCorner.Services.Core.Data.Shared.Request
{

    public class ImageUploadRequestModel
    {
        public string FileName { get; set; } = null!;

        public long Length { get; set; }

        public Stream Content { get; set; } = null!;

    }

}