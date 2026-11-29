using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Catalog;
using Reelix.Domain.Social;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Users;

/// <summary>EF Core mapping of <c>UserProfile</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> entity)
    {
        entity.ToTable("user_profiles", table =>
        {
            table.HasCheckConstraint(
                "CK_user_profiles_friend_history_consent",
                "watch_history_shared_with_friends = (watch_history_shared_with_friends_since IS NOT NULL)");
            table.HasCheckConstraint(
                "CK_user_profiles_friend_ratings_consent",
                "ratings_shared_with_friends = (ratings_shared_with_friends_since IS NOT NULL)");
            table.HasCheckConstraint("CK_user_profiles_avatar_key", "avatar_key IS NULL OR avatar_key IN ('noir', 'cosmic', 'phantom', 'comedy', 'animation', 'adventure', 'robot', 'vampire', 'maestro')");
        });
        entity.HasKey(profile => profile.AccountId);
        entity.Property(profile => profile.AccountId).HasColumnName("account_id");
        entity.Property(profile => profile.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(50);
        entity.Property(profile => profile.Biography)
            .HasColumnName("biography")
            .HasMaxLength(280);
        entity.Property(profile => profile.AvatarKey).HasColumnName("avatar_key").HasMaxLength(24);
        entity.Property(profile => profile.ProfileIsPublic)
            .HasColumnName("profile_is_public")
            .HasDefaultValue(false);
        entity.Property(profile => profile.FavoritesArePublic)
            .HasColumnName("favorites_are_public")
            .HasDefaultValue(false);
        entity.Property(profile => profile.WatchHistoryIsPublic)
            .HasColumnName("watch_history_is_public")
            .HasDefaultValue(false);
        entity.Property(profile => profile.IsDiscoverable)
            .HasColumnName("is_discoverable")
            .HasDefaultValue(false);
        entity.Property(profile => profile.WatchHistorySharedWithFriends)
            .HasColumnName("watch_history_shared_with_friends")
            .HasDefaultValue(false);
        entity.Property(profile => profile.WatchHistorySharedWithFriendsSince)
            .HasColumnName("watch_history_shared_with_friends_since")
            .HasColumnType("timestamp with time zone");
        entity.Property(profile => profile.FavoritesSharedWithFriends)
            .HasColumnName("favorites_shared_with_friends")
            .HasDefaultValue(false);
        entity.Property(profile => profile.RatingsSharedWithFriends)
            .HasColumnName("ratings_shared_with_friends")
            .HasDefaultValue(false);
        entity.Property(profile => profile.RatingsSharedWithFriendsSince)
            .HasColumnName("ratings_shared_with_friends_since")
            .HasColumnType("timestamp with time zone");
        entity.HasIndex(profile => profile.DisplayName)
            .HasDatabaseName("IX_user_profiles_display_name");
        entity.HasOne<UserAccount>()
            .WithOne()
            .HasForeignKey<UserProfile>(profile => profile.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
