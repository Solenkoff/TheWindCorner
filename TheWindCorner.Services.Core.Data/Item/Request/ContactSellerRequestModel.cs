namespace TheWindCorner.Services.Core.Data.Item.Request
{
    using System.ComponentModel.DataAnnotations;

    public class ContactSellerRequestModel
    {
        public Guid ItemId { get; set; }

        public Guid UserId { get; set; }

        [Required]
        [StringLength(2000, MinimumLength = 10)]
        public string Message { get; set; } = null!;

    }

}