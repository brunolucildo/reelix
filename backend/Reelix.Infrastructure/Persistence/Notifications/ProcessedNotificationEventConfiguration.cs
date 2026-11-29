using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Notifications;

namespace Reelix.Infrastructure.Persistence.Notifications;

/// <summary>EF Core mapping of <c>ProcessedNotificationEvent</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class ProcessedNotificationEventConfiguration : IEntityTypeConfiguration<ProcessedNotificationEvent>
{
    public void Configure(EntityTypeBuilder<ProcessedNotificationEvent> entity)
    {
        entity.ToTable("notification_processed_social_events", table =>
            table.HasCheckConstraint(
                "CK_notification_processed_social_events_outcome",
                "outcome IN ('created', 'disabled', 'obsolete')"));
        entity.HasKey(processed => processed.EventId);
        entity.Property(processed => processed.EventId).HasColumnName("event_id");
        entity.Property(processed => processed.Outcome)
            .HasColumnName("outcome")
            .HasMaxLength(12)
            .IsRequired();
        entity.Property(processed => processed.ProcessedAt)
            .HasColumnName("processed_at")
            .HasColumnType("timestamp with time zone");
        entity.HasOne<Domain.Social.SocialEvent>()
            .WithOne()
            .HasForeignKey<ProcessedNotificationEvent>(processed => processed.EventId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
