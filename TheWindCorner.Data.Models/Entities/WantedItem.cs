namespace TheWindCorner.Data.Models.Entities
{
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using Microsoft.EntityFrameworkCore;
    using TheWindCorner.Data.Models.Entities.Comments;
    using TheWindCorner.Data.Models.Entities.Contracts;
    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.User;

    using static TheWindCorner.Data.Common.EntityValidationConstants.WantedItem;
    using static TheWindCorner.Data.Common.EntityValidationMessages.WantedItem;

    [Comment("Item that an user is looking for")]
    public class WantedItem : INotifiableEntity, IDeletableEntity
    {

        [Key]
        [Comment("The identifier of the wanted item")]
        public Guid Id { get; set; } = Guid.NewGuid();

        [NotMapped]
        [Comment("The entity type used for notification routing")]
        public NotifiableEntityType EntityType => NotifiableEntityType.WantedItem;

        [Required]
        [Comment("The Category of the Item")]
        public Category Category { get; set; }

        [Required]
        [MinLength(TitleMinLength, ErrorMessage = TitleMinLengthMessage)]
        [MaxLength(TitleMaxLength, ErrorMessage = TitleMaxLengthMessage)]
        [Comment("A short descriptive title for the wanted item")]
        public string Title { get; set; } = null!;

        [Required]
        [MinLength(DescriptionMinLength, ErrorMessage = DescriptionMinLengthMessage)]
        [MaxLength(DescriptionMaxLength, ErrorMessage = DescriptionMaxLengthMessage)]
        [Comment("A full description of the wanted item")]
        public string Description { get; set; } = null!;

        [Required]
        [Comment("The date and time, when the sought item was listed")]
        public DateTime DateAdded { get; set; }

        [Required]
        [Comment("If the wanted item has been approved for listing")]
        public bool IsApproved { get; set; } = false;

        [Required]
        [Comment("If the wanted item has been bought")]
        public bool IsFulfilled { get; set; } = false;

        [Required]
        [Comment("If the wanted item has been deleted")]
        public bool IsDeleted { get; set; } = false;

        [Required]
        [Comment("The Identifier of the user who added the listing of the item they are seeking")]
        public Guid CreatedById { get; set; }

        [ForeignKey(nameof(CreatedById))]
        [Comment("The user who added the listing of the item they are seeking")]
        public virtual ApplicationUser CreatedBy { get; set; } = null!;

        [Comment("All the comments made on the wanted item")]
        public virtual ICollection<WantedItemComment> Comments { get; set; } = new HashSet<WantedItemComment>();

    }
}
