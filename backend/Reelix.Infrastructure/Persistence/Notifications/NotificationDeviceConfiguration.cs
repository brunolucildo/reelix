using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Notifications;

namespace Reelix.Infrastructure.Persistence.Notifications;

/// <summary>EF Core mapping of <c>NotificationDevice</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class NotificationDeviceConfiguration : IEntityTypeConfiguration<NotificationDevice>
{
    public void Configure(EntityTypeBuilder<NotificationDevice> entity)
    {
        entity.ToTable("notification_devices", table =>
            table.HasCheckConstraint(
                "CK_notification_devices_platform",
                "platform IN ('Ios', 'Android')"));
        entity.HasKey(device => device.Id);
        entity.Property(device => device.Id).HasColumnName("id");
        entity.Property(device => device.AccountId).HasColumnName("account_id");
        entity.Property(device => device.InstallationId).HasColumnName("installation_id");
        entity.Property(device => device.ExpoPushToken)
            .HasColumnName("expo_push_token")
            .HasMaxLength(255)
            .IsRequired();
        entity.Property(device => device.Platform)
            .HasColumnName("platform")
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired();
        entity.Property(device => device.ProjectId).HasColumnName("project_id");
        entity.Property(device => device.IsActive).HasColumnName("is_active");
        entity.Property(device => device.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone");
        entity.Property(device => device.LastRegisteredAt)
            .HasColumnName("last_registered_at")
            .HasColumnType("timestamp with time zone");
        entity.HasIndex(device => device.InstallationId)
            .IsUnique()
            .HasDatabaseName("UX_notification_devices_installation");
        entity.HasIndex(device => device.ExpoPushToken)
            .IsUnique()
            .HasFilter("is_active")
            .HasDatabaseName("UX_notification_devices_active_token");
        entity.HasIndex(device => new { device.AccountId, device.IsActive })
            .HasDatabaseName("IX_notification_devices_account_active");
        entity.HasOne<Domain.Users.UserAccount>()
            .WithMany()
            .HasForeignKey(device => device.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
