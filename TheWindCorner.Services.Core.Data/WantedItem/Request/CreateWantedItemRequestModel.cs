namespace TheWindCorner.Services.Core.Data.WantedItem.Request
{
    using System.ComponentModel.DataAnnotations;

    using TheWindCorner.Services.Core.Data.Shared.Request;

    using static TheWindCorner.Data.Common.EntityValidationConstants.WantedItem;

    public class CreateWantedItemRequestModel
    {
        [Required]
        public string Category { get; set; } = null!;

        [Required]
        [StringLength(TitleMaxLength,
            MinimumLength = TitleMinLength)]
        public string Title { get; set; } = null!;

        [Required]
        [StringLength(DescriptionMaxLength,
            MinimumLength = DescriptionMinLength)]
        public string Description { get; set; } = null!;

        public Guid CreatedById { get; set; }

        public List<ImageUploadRequestModel> Images { get; set; } = new();
    }
}