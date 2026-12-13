namespace TheWindCorner.Data.Models.Entities
{
    using TheWindCorner.Data.Models.User;


    public class UserFavoriteItem
    {
        public Guid UserId { get; set; }

        public virtual ApplicationUser User { get; set; } = null!;

        public Guid ItemId { get; set; }

        public virtual Item Item { get; set; } = null!;

        public DateTime DateAdded { get; set; }

    }

}