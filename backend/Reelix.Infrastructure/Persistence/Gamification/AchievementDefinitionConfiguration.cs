using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Gamification;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Gamification;

/// <summary>EF Core mapping of <c>AchievementDefinition</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class AchievementDefinitionConfiguration : IEntityTypeConfiguration<AchievementDefinition>
{
    public void Configure(EntityTypeBuilder<AchievementDefinition> entity)
    {
        entity.ToTable("achievement_definitions", table =>
        {
            table.HasCheckConstraint(
                "CK_achievement_definitions_threshold_version",
                "threshold > 0 AND version > 0");
            table.HasCheckConstraint(
                "CK_achievement_definitions_rule_type",
                "rule_type IN ('MovieCount', 'EpisodeCount', 'SeriesCount', 'MovieGenreCount')");
        });
        entity.HasKey(definition => definition.Id);
        entity.Property(definition => definition.Id).HasColumnName("id");
        entity.Property(definition => definition.Code)
            .HasColumnName("code")
            .HasMaxLength(60)
            .IsRequired();
        entity.Property(definition => definition.Title)
            .HasColumnName("title")
            .HasMaxLength(100)
            .IsRequired();
        entity.Property(definition => definition.Description)
            .HasColumnName("description")
            .HasMaxLength(240)
            .IsRequired();
        entity.Property(definition => definition.RuleType)
            .HasColumnName("rule_type")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();
        entity.Property(definition => definition.Threshold)
            .HasColumnName("threshold")
            .IsRequired();
        entity.Property(definition => definition.Version)
            .HasColumnName("version")
            .IsRequired();
        entity.Property(definition => definition.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true);
        entity.HasIndex(definition => definition.Code)
            .IsUnique()
            .HasDatabaseName("UX_achievement_definitions_code");
        entity.HasData(AchievementDefinition.InitialCatalog);
    }
}
