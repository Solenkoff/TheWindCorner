namespace TheWindCorner.Web.ViewModels.Item
{
    using System.ComponentModel.DataAnnotations;
    using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

    public class ContactSellerInputModel
    {
        public Guid ItemId { get; set; }

        [ValidateNever]
        public string SellerUserName { get; set; } = null!;

        [ValidateNever]
        public string Subject { get; set; } = null!;

        [Required(ErrorMessage = "Please enter a message.")]
        [StringLength(2000, MinimumLength = 10,
            ErrorMessage = "The message must be between 10 and 2000 characters.")]
        public string Message { get; set; } = null!;

    }

}