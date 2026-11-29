using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Notifications;

namespace Reelix.Infrastructure.Persistence.Notifications;

/// <summary>EF Core mapping of <c>NotificationPreferences</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class NotificationPreferencesConfiguration : IEntityTypeConfiguration<NotificationPreferences>
{
    public void Configure(EntityTypeBuilder<NotificationPreferences> entity)
    {
        entity.ToTable("notification_preferences");
        entity.HasKey(preferences => preferences.AccountId);
        entity.Property(preferences => preferences.AccountId).HasColumnName("account_id");
        entity.Property(preferences => preferences.SocialEnabled).HasColumnName("social_enabled");
        entity.Property(preferences => preferences.NewEpisodeEnabled).HasColumnName("new_episode_enabled");
        entity.Property(preferences => preferences.PremiereEnabled).HasColumnName("premiere_enabled");
        entity.HasOne<Domain.Users.UserAccount>()
            .WithOne()
            .HasForeignKey<NotificationPreferences>(preferences => preferences.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
