using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Notifications;

namespace Reelix.Infrastructure.Persistence.Notifications;

/// <summary>EF Core mapping of <c>NotificationDelivery</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class NotificationDeliveryConfiguration : IEntityTypeConfiguration<NotificationDelivery>
{
    public void Configure(EntityTypeBuilder<NotificationDelivery> entity)
    {
        entity.ToTable("notification_deliveries", table =>
            table.HasCheckConstraint(
                "CK_notification_deliveries_status",
                "status IN ('Pending', 'Ticketed', 'Completed', 'Failed', 'Cancelled')"));
        entity.HasKey(delivery => delivery.Id);
        entity.Property(delivery => delivery.Id).HasColumnName("id");
        entity.Property(delivery => delivery.NotificationId).HasColumnName("notification_id");
        entity.Property(delivery => delivery.DeviceId).HasColumnName("device_id");
        entity.Property(delivery => delivery.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(12)
            .IsRequired();
        entity.Property(delivery => delivery.AttemptCount).HasColumnName("attempt_count");
        entity.Property(delivery => delivery.NextAttemptAt)
            .HasColumnName("next_attempt_at")
            .HasColumnType("timestamp with time zone");
        entity.Property(delivery => delivery.LeaseId).HasColumnName("lease_id");
        entity.Property(delivery => delivery.LeaseUntil)
            .HasColumnName("lease_until")
            .HasColumnType("timestamp with time zone");
        entity.Property(delivery => delivery.ExpoTicketId)
            .HasColumnName("expo_ticket_id")
            .HasMaxLength(100);
        entity.Property(delivery => delivery.ExpoTicketCreatedAt)
            .HasColumnName("expo_ticket_created_at")
            .HasColumnType("timestamp with time zone");
        entity.Property(delivery => delivery.ReceiptCheckCount)
            .HasColumnName("receipt_check_count");
        entity.Property(delivery => delivery.ReceiptCheckAt)
            .HasColumnName("receipt_check_at")
            .HasColumnType("timestamp with time zone");
        entity.Property(delivery => delivery.LastErrorCode)
            .HasColumnName("last_error_code")
            .HasMaxLength(80);
        entity.Property(delivery => delivery.CompletedAt)
            .HasColumnName("completed_at")
            .HasColumnType("timestamp with time zone");
        entity.HasIndex(delivery => new { delivery.NotificationId, delivery.DeviceId })
            .IsUnique()
            .HasDatabaseName("UX_notification_deliveries_notification_device");
        entity.HasIndex(delivery => new
            {
                delivery.Status,
                delivery.NextAttemptAt,
                delivery.LeaseUntil,
            })
            .HasDatabaseName("IX_notification_deliveries_pending");
        entity.HasIndex(delivery => new { delivery.Status, delivery.ReceiptCheckAt })
            .HasDatabaseName("IX_notification_deliveries_receipts");
        entity.HasOne<UserNotification>()
            .WithMany()
            .HasForeignKey(delivery => delivery.NotificationId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<NotificationDevice>()
            .WithMany()
            .HasForeignKey(delivery => delivery.DeviceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
