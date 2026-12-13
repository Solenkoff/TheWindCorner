namespace TheWindCorner.Data.Models.User
{
    using Microsoft.AspNetCore.Identity;
    using Microsoft.EntityFrameworkCore;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Models.Entities.Contracts;
    using static TheWindCorner.Data.Common.EntityValidationConstants.User;
    using static TheWindCorner.Data.Common.EntityValidationMessages.User;


    public class ApplicationUser : IdentityUser<Guid>, IAuditDeletableEntity
    {
        public ApplicationUser()
        {
            this.Id = Guid.NewGuid();
        }

        [PersonalData]
        [MaxLength(FirstNameMaxLength, ErrorMessage = FirstNameMaxLengthMessage)]
        [Comment("The first name of the user")]
        public string? FirstName { get; set; }

        [PersonalData]
        [MaxLength(LastNameMaxLength, ErrorMessage = LastNameMaxLengthMessage)]
        [Comment("The last name of the user")]
        public string? LastName { get; set; }

        [Comment("The path or URL of the user's profile image")]
        public string? ProfileImagePath { get; set; }

        [Comment("The Identifier of the home spot of the user")]
        public Guid? HomeSpotId { get; set; }

        [ForeignKey(nameof(HomeSpotId))]
        [Comment("The home spot of the user")]
        public Spot? HomeSpot { get; set; }

        [Required]
        [Comment("The date and time when the user has been created")]
        public DateTime CreatedOn { get; set; }

        [Comment("The date and time when the user has been modified")]
        public DateTime? ModifiedOn { get; set; }

        [Required]
        [Comment("If the user has been deleted")]
        public bool IsDeleted { get; set; } = false;

        [Comment("The date and time when the user has been deleted")]
        public DateTime? DeletedOn { get; set; }


        [Comment("All the items the user has listed for sale")]
        public virtual ICollection<Item> ItemsForSale { get; set; } = new HashSet<Item>();

        [Comment("All the items listed, that the user is looking for")]
        public virtual ICollection<WantedItem> WantedItems { get; set; } = new HashSet<WantedItem>();

        [Comment("Spots added by this user")]
        public virtual ICollection<Spot> AddedSpots { get; set; } = new HashSet<Spot>();

        [Comment("Events created by this user")]
        public virtual ICollection<Event> Events { get; set; } = new HashSet<Event>();

        [Comment("Blog posts created by this user")]
        public virtual ICollection<BlogPost> BlogPosts { get; set; } = new HashSet<BlogPost>();

        [Comment("All favorite items of this user")]
        public virtual ICollection<UserFavoriteItem> FavoriteItems { get; set; } = new HashSet<UserFavoriteItem>();

    }

}
