namespace TheWindCorner.Web.ViewModels.WantedItem
{
    using System.ComponentModel.DataAnnotations;

    using Microsoft.AspNetCore.Http;

    using TheWindCorner.Web.ViewModels.Item;

    using static TheWindCorner.Data.Common.EntityValidationConstants.WantedItem;
    using static TheWindCorner.Common.InputValidationMessages.WantedItem;

    public class WantedItemFormInputModel
    {
        public Guid? Id { get; set; }

        [Required(ErrorMessage = CategoryRequiredMessage)]
        public string Category { get; set; } = null!;

        [Required(ErrorMessage = TitleRequiredMessage)]
        [StringLength(TitleMaxLength,
            MinimumLength = TitleMinLength,
            ErrorMessage = TitleLengthMessage)]
        public string Title { get; set; } = null!;

        [Required(ErrorMessage = DescriptionRequiredMessage)]
        [StringLength(DescriptionMaxLength,
            MinimumLength = DescriptionMinLength,
            ErrorMessage = DescriptionLengthMessage)]
        public string Description { get; set; } = null!;

        [Display(Name = "Equipment photos")]
        public List<IFormFile>? Images { get; set; } = new();

        public List<Guid>? ExistingImageIds { get; set; } = new();

        public List<string>? ImageOrder { get; set; } = new();

        public List<ItemFormImageViewModel>? ExistingImages { get; set; } = new();

    }

}