using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Catalog;
using Reelix.Domain.Social;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Users;

/// <summary>EF Core mapping of <c>UserPreferences</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class UserPreferencesConfiguration : IEntityTypeConfiguration<UserPreferences>
{
    public void Configure(EntityTypeBuilder<UserPreferences> entity)
    {
        entity.ToTable("user_preferences");
        entity.HasKey(preferences => preferences.AccountId);
        entity.Property(preferences => preferences.AccountId).HasColumnName("account_id");
        entity.Property(preferences => preferences.CurrentStep)
            .HasColumnName("current_step")
            .HasMaxLength(30)
            .IsRequired();
        entity.Property(preferences => preferences.CompletedAt)
            .HasColumnName("completed_at")
            .HasColumnType("timestamp with time zone");
        entity.HasOne<UserAccount>()
            .WithOne()
            .HasForeignKey<UserPreferences>(preferences => preferences.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
