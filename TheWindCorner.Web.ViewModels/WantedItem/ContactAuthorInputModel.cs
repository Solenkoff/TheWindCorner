namespace TheWindCorner.Web.ViewModels.WantedItem
{
    using System.ComponentModel.DataAnnotations;
    using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

    public class ContactAuthorInputModel
    {
        public Guid WantedItemId { get; set; }

        [ValidateNever]
        public string AuthorUserName { get; set; } = null!;

        [ValidateNever]
        public string Subject { get; set; } = null!;

        [Required(ErrorMessage = "Please enter a message.")]
        [StringLength(2000, MinimumLength = 10,
            ErrorMessage = "The message must be between 10 and 2000 characters.")]
        public string Message { get; set; } = null!;

    }

}