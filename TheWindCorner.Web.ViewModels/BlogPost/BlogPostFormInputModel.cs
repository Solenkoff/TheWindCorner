namespace TheWindCorner.Web.ViewModels.BlogPost
{
    using Microsoft.AspNetCore.Http;
    using System.ComponentModel.DataAnnotations;

    using TheWindCorner.Web.ViewModels.Item;

    using static TheWindCorner.Data.Common.EntityValidationConstants.BlogPost;


    public class BlogPostFormInputModel
    {
        public Guid? Id { get; set; }

        [Required(ErrorMessage = "Please enter a title.")]
        [StringLength(TitleMaxLength, MinimumLength = TitleMinLength)]
        public string Title { get; set; } = null!;

        [Required(ErrorMessage = "Please enter a short text.")]
        [StringLength(ShortTextMaxLength, MinimumLength = ShortTextMinLength)]
        [Display(Name = "Short text")]
        public string ShortText { get; set; } = null!;

        [Required(ErrorMessage = "Please enter the article text.")]
        [StringLength(FullTextMaxLength, MinimumLength = FullTextMinLength)]
        [Display(Name = "Article text")]
        public string FullText { get; set; } = null!;

        public List<IFormFile>? Images { get; set; } = new();

        public List<Guid>? ExistingImageIds { get; set; } = new();

        public List<string>? ImageOrder { get; set; } = new();

        public List<ItemFormImageViewModel>? ExistingImages { get; set; } = new();

    }

}