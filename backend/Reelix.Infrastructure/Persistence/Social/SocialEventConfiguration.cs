using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Catalog;
using Reelix.Domain.Social;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Social;

/// <summary>EF Core mapping of <c>SocialEvent</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class SocialEventConfiguration : IEntityTypeConfiguration<SocialEvent>
{
    public void Configure(EntityTypeBuilder<SocialEvent> entity)
    {
        entity.ToTable("social_events", table =>
        {
            table.HasCheckConstraint(
                "CK_social_events_distinct_accounts",
                "actor_account_id <> recipient_account_id");
            table.HasCheckConstraint(
                "CK_social_events_version_and_type",
                "event_version > 0 AND event_type IN ('friend.requested', 'friend.accepted')");
        });
        entity.HasKey(socialEvent => socialEvent.Id);
        entity.Property(socialEvent => socialEvent.Id).HasColumnName("id");
        entity.Property(socialEvent => socialEvent.EventType)
            .HasColumnName("event_type")
            .HasMaxLength(40)
            .IsRequired();
        entity.Property(socialEvent => socialEvent.EventVersion)
            .HasColumnName("event_version")
            .IsRequired();
        entity.Property(socialEvent => socialEvent.ActorAccountId).HasColumnName("actor_account_id");
        entity.Property(socialEvent => socialEvent.RecipientAccountId).HasColumnName("recipient_account_id");
        entity.Property(socialEvent => socialEvent.OccurredAt)
            .HasColumnName("occurred_at")
            .HasColumnType("timestamp with time zone");
        entity.HasIndex(socialEvent => new
            {
                socialEvent.RecipientAccountId,
                socialEvent.OccurredAt,
            })
            .HasDatabaseName("IX_social_events_recipient_occurred_at");
        entity.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(socialEvent => socialEvent.ActorAccountId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(socialEvent => socialEvent.RecipientAccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
