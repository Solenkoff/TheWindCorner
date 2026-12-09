namespace TheWindCorner.Services.Core.Data.Event.Request
{
    using System.ComponentModel.DataAnnotations;

    using TheWindCorner.Services.Core.Data.Shared.Request;

    using static TheWindCorner.Data.Common.EntityValidationConstants.Event;


    public class SaveEventRequestModel
    {
        public Guid? Id { get; set; }

        public Guid UserId { get; set; }

        [Required]
        [StringLength(TitleMaxLength, MinimumLength = TitleMinLength)]
        public string Title { get; set; } = null!;

        [Required]
        [StringLength(ShortDescriptionMaxLength, MinimumLength = ShortDescriptionMinLength)]
        public string ShortDescription { get; set; } = null!;

        [Required]
        [StringLength(FullDescriptionMaxLength, MinimumLength = FullDescriptionMinLength)]
        public string FullDescription { get; set; } = null!;

        [Required]
        [StringLength(LocationMaxLength, MinimumLength = LocationMinLength)]
        public string Location { get; set; } = null!;

        public DateTime Start { get; set; }

        public DateTime End { get; set; }

        public List<ImageUploadRequestModel> Images
        { get; set; } = new();

        public List<Guid> ExistingImageIds
        { get; set; } = new();

        public List<string> ImageOrder
        { get; set; } = new();

    }

}