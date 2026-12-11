namespace TheWindCorner.Services.Core.Data.BlogPost.Request
{
    using System.ComponentModel.DataAnnotations;

    using TheWindCorner.Services.Core.Data.Shared.Request;

    using static TheWindCorner.Data.Common.EntityValidationConstants.BlogPost;


    public class SaveBlogPostRequestModel
    {
        public Guid? Id { get; set; }

        public Guid UserId { get; set; }

        [Required]
        [StringLength(TitleMaxLength, MinimumLength = TitleMinLength)]
        public string Title { get; set; } = null!;

        [Required]
        [StringLength(ShortTextMaxLength, MinimumLength = ShortTextMinLength)]
        public string ShortText { get; set; } = null!;

        [Required]
        [StringLength(FullTextMaxLength, MinimumLength = FullTextMinLength)]
        public string FullText { get; set; } = null!;

        public List<ImageUploadRequestModel> Images { get; set; } = new();

        public List<Guid> ExistingImageIds { get; set; } = new();

        public List<string> ImageOrder { get; set; } = new();

    }

}