namespace TheWindCorner.Services.Core.Data.Shared.Response
{
    public class ImageUploadValidationResult
    {
        public bool IsValid { get; set; }

        public string? ErrorMessage { get; set; }
    }
}