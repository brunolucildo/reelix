using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Gamification;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Gamification;

/// <summary>EF Core mapping of <c>GamificationPreferences</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class GamificationPreferencesConfiguration : IEntityTypeConfiguration<GamificationPreferences>
{
    public void Configure(EntityTypeBuilder<GamificationPreferences> entity)
    {
        entity.ToTable("gamification_preferences");
        entity.HasKey(preferences => preferences.AccountId);
        entity.Property(preferences => preferences.AccountId).HasColumnName("account_id");
        entity.Property(preferences => preferences.BadgesPublic)
            .HasColumnName("badges_public")
            .HasDefaultValue(true)
            .IsRequired();
        entity.Property(preferences => preferences.RankingEnabled)
            .HasColumnName("ranking_enabled")
            .HasDefaultValue(false)
            .IsRequired();
        entity.Property(preferences => preferences.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        entity.HasOne<UserAccount>()
            .WithOne()
            .HasForeignKey<GamificationPreferences>(preferences => preferences.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
