namespace TheWindCorner.Services.Core.Data.Item.Request
{
    using System.ComponentModel.DataAnnotations;

    using TheWindCorner.Common.Attributes;
    using TheWindCorner.Services.Core.Data.Shared.Request;

    using static TheWindCorner.Data.Common.EntityValidationConstants.Item;

    public class CreateItemRequestModel
    {
        [Required]
        public string Category { get; set; } = null!;

        [Required]
        public string ItemType { get; set; } = null!;

        [Required]
        [StringLength(TitleMaxLength, MinimumLength = TitleMinLength)]
        public string Title { get; set; } = null!;

        [MaxLength(BrandMaxLength)]
        public string? Brand { get; set; }

        [MaxLength(ModelMaxLength)]
        public string? Model { get; set; }

        [MaxLength(SizeMaxLength)]
        public string? Size { get; set; }

        [RangeUntilCurrentYear(MinYear)]
        public int? Year { get; set; }

        [Range(typeof(int), PriceMinValue, PriceMaxValue)]
        public int Price { get; set; }

        [Required]
        [StringLength(DescriptionMaxLength,
            MinimumLength = DescriptionMinLength)]
        public string Description { get; set; } = null!;

        public Guid CreatedById { get; set; }

        public List<ImageUploadRequestModel> Images { get; set; } = new();
    }
}