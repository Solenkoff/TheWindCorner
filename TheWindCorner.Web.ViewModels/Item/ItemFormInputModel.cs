namespace TheWindCorner.Web.ViewModels.Item
{
    using System.ComponentModel.DataAnnotations;

    using Microsoft.AspNetCore.Http;

    using TheWindCorner.Common.Attributes;

    using static TheWindCorner.Data.Common.EntityValidationConstants.Item;
    using static TheWindCorner.Data.Common.EntityValidationMessages.Item;
    using static TheWindCorner.Common.InputValidationMessages.Item;

    public class ItemFormInputModel
    {
        public Guid? Id { get; set; }

        [Required(ErrorMessage = CategoryRequiredMessage)]
        public string Category { get; set; } = null!;

        [Required(ErrorMessage = ItemTypeRequiredMessage)]
        [Display(Name = "Item type")]
        public string ItemType { get; set; } = null!;

        [Required(ErrorMessage = TitleRequiredMessage)]
        [StringLength(TitleMaxLength,
            MinimumLength = TitleMinLength,
            ErrorMessage = TitleLengthMessage)]
        public string Title { get; set; } = null!;

        [MaxLength(BrandMaxLength,
            ErrorMessage = BrandMaxLengthMessage)]
        public string? Brand { get; set; }

        [MaxLength(ModelMaxLength,
            ErrorMessage = ModelMaxLengthMessage)]
        public string? Model { get; set; }

        [MaxLength(SizeMaxLength,
            ErrorMessage = SizeMaxLengthMessage)]
        public string? Size { get; set; }

        [RangeUntilCurrentYear(MinYear,
            ErrorMessage = YearValidationMessage)]
        public int? Year { get; set; }

        [Required(ErrorMessage = PriceRequiredMessage)]
        [Range(typeof(int), PriceMinValue, PriceMaxValue,
            ErrorMessage = PriceRangeMessage)]
        public int? Price { get; set; }

        [Required(ErrorMessage = DescriptionRequiredMessage)]
        [StringLength(DescriptionMaxLength,
            MinimumLength = DescriptionMinLength,
            ErrorMessage = DescriptionLengthMessage)]
        public string Description { get; set; } = null!;

        [Display(Name = "Equipment photos")]
        public List<IFormFile>? Images { get; set; } = new();

        public List<Guid>? ExistingImageIds { get; set; } = new();

        public List<ItemFormImageViewModel>? ExistingImages { get; set; } = new();

        public List<string>? ImageOrder { get; set; } = new();

    }

}