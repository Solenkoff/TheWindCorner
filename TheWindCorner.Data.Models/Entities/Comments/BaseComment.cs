namespace TheWindCorner.Data.Models.Entities.Comments
{
    using Microsoft.EntityFrameworkCore;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using TheWindCorner.Data.Models.Entities.Contracts;
    using TheWindCorner.Data.Models.User;
    using static TheWindCorner.Data.Common.EntityValidationConstants.Comment;
    using static TheWindCorner.Data.Common.EntityValidationMessages.Comment;


    [Comment("The comment on an entity")]
    public abstract class BaseComment : IDeletableEntity
    {

        [Key]
        [Comment("The identifier of the comment made")]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        [MaxLength(ContentMaxLength, ErrorMessage = ContentMaxLengthMessage)]
        [Comment("The full text of the comment")]
        public string Content { get; set; } = null!;

        [Required]
        [Comment("The date and time the comment was added")]
        public DateTime CommentedOn { get; set; }

        [Required]
        [Comment("If the comment has been edited")]
        public bool IsEdited { get; set; } = false;

        [Required]
        [Comment("If the comment has been deleted")]
        public bool IsDeleted { get; set; } = false;

        [Required]
        [Comment("The identifier of the user, who made the comment")]
        public Guid AuthorId { get; set; }

        [ForeignKey(nameof(AuthorId))]
        [Comment("The user, who made the comment")]
        public virtual ApplicationUser Author { get; set; } = null!;

    }
}
