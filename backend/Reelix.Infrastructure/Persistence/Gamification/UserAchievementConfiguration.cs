using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Gamification;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Gamification;

/// <summary>EF Core mapping of <c>UserAchievement</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class UserAchievementConfiguration : IEntityTypeConfiguration<UserAchievement>
{
    public void Configure(EntityTypeBuilder<UserAchievement> entity)
    {
        entity.ToTable("user_achievements", table =>
            table.HasCheckConstraint(
                "CK_user_achievements_status",
                "status IN ('Earned', 'Revoked')"));
        entity.HasKey(achievement => new { achievement.AccountId, achievement.DefinitionId });
        entity.Property(achievement => achievement.AccountId).HasColumnName("account_id");
        entity.Property(achievement => achievement.DefinitionId).HasColumnName("definition_id");
        entity.Property(achievement => achievement.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        entity.Property(achievement => achievement.FirstEarnedAt)
            .HasColumnName("first_earned_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        entity.Property(achievement => achievement.LastEarnedAt)
            .HasColumnName("last_earned_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        entity.Property(achievement => achievement.LastRevokedAt)
            .HasColumnName("last_revoked_at")
            .HasColumnType("timestamp with time zone");
        entity.Property(achievement => achievement.ReactivatedAt)
            .HasColumnName("reactivated_at")
            .HasColumnType("timestamp with time zone");
        entity.Property(achievement => achievement.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        entity.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(achievement => achievement.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<AchievementDefinition>()
            .WithMany()
            .HasForeignKey(achievement => achievement.DefinitionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
