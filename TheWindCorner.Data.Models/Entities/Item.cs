namespace TheWindCorner.Data.Models.Entities
{
    using System;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using Microsoft.EntityFrameworkCore;

    using TheWindCorner.Common.Attributes;
    using TheWindCorner.Data.Models.Entities.Contracts;
    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.User;
    using TheWindCorner.Data.Models.Entities.Comments;

    using static TheWindCorner.Data.Common.EntityValidationConstants.Item;
    using static TheWindCorner.Data.Common.EntityValidationMessages.Item;

    [Comment("Item listed for sale")]
    public class Item : INotifiableEntity, IDeletableEntity
    {
        [Key]
        [Comment("Item Identifier")]
        public Guid Id { get; set; } = Guid.NewGuid();

        [NotMapped]
        [Comment("The entity type used for notification routing")]
        public NotifiableEntityType EntityType => NotifiableEntityType.Item;

        [Required]
        [Comment("The Category of the Item")]
        public Category Category { get; set; }

        [Required]
        [Comment("The Type of the Item")]
        public ItemType ItemType { get; set; }

        [Required]
        [MinLength(TitleMinLength, ErrorMessage = TitleMinLengthMessage)]
        [MaxLength(TitleMaxLength, ErrorMessage = TitleMaxLengthMessage)]
        [Comment("A short descriptive title for the item")]
        public string Title { get; set; } = null!;

        [MaxLength(SizeMaxLength)]
        [Comment("The Size of the Item")]
        public string? Size { get; set; }

        [MaxLength(BrandMaxLength)]
        [Comment("The Brand Name of the Item")]
        public string? Brand { get; set; }

        [MaxLength(ModelMaxLength)]
        [Comment("The Model Name of the Item")]
        public string? Model { get; set; }

        [RangeUntilCurrentYear(MinYear, ErrorMessage = YearValidationMessage)]
        [Comment("The Year of the Item's production or collection")]
        public int? Year { get; set; }

        [Required]
        [Range(typeof(decimal), PriceMinValue, PriceMaxValue)]
        [Comment("The Price of the Item")]
        public decimal Price { get; set; }

        [Required]
        [MinLength(DescriptionMinLength, ErrorMessage = DescriptionMinLengthMessage)]
        [MaxLength(DescriptionMaxLength, ErrorMessage = DescriptionMaxLengthMessage)]
        [Comment("A full description of the item")]
        public string Description { get; set; } = null!;

        [Required]
        [Comment("The date and time, when the item was listed for sale")]
        public DateTime DateAdded { get; set; }

        [Required]
        [Comment("If the Item has been sold")]
        public bool IsSold { get; set; } = false;

        [Required]
        [Comment("If the Item has been deleted")]
        public bool IsDeleted { get; set; } = false;

        [Required]
        [Comment("The Identifier of the user who added the item listing")]
        public Guid CreatedById { get; set; }

        [ForeignKey(nameof(CreatedById))]
        [Comment("The user who added the item listing")]
        public virtual ApplicationUser CreatedBy { get; set; } = null!;

        [Comment("All the comments made on the item")]
        public virtual ICollection<ItemComment> Comments { get; set; } = new HashSet<ItemComment>();

        [Comment("All users that favore this item")]
        public virtual ICollection<UserFavoriteItem> FavoritedByUsers { get; set; } = new HashSet<UserFavoriteItem>();

    }
}
