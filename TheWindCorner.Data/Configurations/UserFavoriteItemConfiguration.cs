namespace TheWindCorner.Data.Configurations
{
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    using TheWindCorner.Data.Models.Entities;

    public class UserFavoriteItemConfiguration : IEntityTypeConfiguration<UserFavoriteItem>
    {
        public void Configure(EntityTypeBuilder<UserFavoriteItem> builder)
        {
            builder.HasKey(ufi => new
            {
                ufi.UserId,
                ufi.ItemId
            });

            builder.HasOne(ufi => ufi.User)
                .WithMany(u => u.FavoriteItems)
                .HasForeignKey(ufi => ufi.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(ufi => ufi.Item)
                .WithMany(i => i.FavoritedByUsers)
                .HasForeignKey(ufi => ufi.ItemId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasIndex(ufi => ufi.ItemId);

            builder.HasQueryFilter(ufi => !ufi.Item.IsDeleted);

        }
    }
}