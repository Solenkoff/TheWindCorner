namespace TheWindCorner.Web.ViewModels.Event
{
    using Microsoft.AspNetCore.Http;
    using System.ComponentModel.DataAnnotations;

    using TheWindCorner.Web.ViewModels.Item;

    using static TheWindCorner.Data.Common.EntityValidationConstants.Event;
    using static TheWindCorner.Data.Common.EntityValidationMessages.Event;

    public class EventFormInputModel
    {
        public Guid? Id { get; set; }

        [Required(ErrorMessage = "Please enter a title.")]
        [StringLength(TitleMaxLength, MinimumLength = TitleMinLength)]
        public string Title { get; set; } = null!;

        [Required(ErrorMessage = "Please enter a short description.")]
        [StringLength(ShortDescriptionMaxLength, MinimumLength = ShortDescriptionMinLength)]
        [Display(Name = "Short description")]
        public string ShortDescription { get; set; } = null!;

        [Required(ErrorMessage = "Please enter a full description.")]
        [StringLength(FullDescriptionMaxLength, MinimumLength = FullDescriptionMinLength)]
        [Display(Name = "Full description")]
        public string FullDescription { get; set; } = null!;

        [Required(ErrorMessage = "Please enter a location.")]
        [StringLength(LocationMaxLength, MinimumLength = LocationMinLength)]
        public string Location { get; set; } = null!;

        [Required(ErrorMessage = "Please enter a start date and time.")]
        [Display(Name = "Start date and time")]
        public DateTime? Start { get; set; }

        [Required(ErrorMessage = "Please enter end date and time.")]
        [Display(Name = "End date and time")]
        public DateTime? End { get; set; }

        public List<IFormFile>? Images { get; set; } = new();

        public List<Guid>? ExistingImageIds { get; set; } = new();

        public List<string>? ImageOrder { get; set; } = new();

        public List<ItemFormImageViewModel>? ExistingImages
        { get; set; } = new();

    }

}