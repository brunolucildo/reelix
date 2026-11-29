using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Notifications;

namespace Reelix.Infrastructure.Persistence.Notifications;

/// <summary>EF Core mapping of <c>UserNotification</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class UserNotificationConfiguration : IEntityTypeConfiguration<UserNotification>
{
    public void Configure(EntityTypeBuilder<UserNotification> entity)
    {
        entity.ToTable("user_notifications", table =>
            table.HasCheckConstraint(
                "CK_user_notifications_category",
                "category IN ('Social', 'NewEpisode', 'Premiere')"));
        entity.HasKey(notification => notification.Id);
        entity.Property(notification => notification.Id).HasColumnName("id");
        entity.Property(notification => notification.AccountId).HasColumnName("account_id");
        entity.Property(notification => notification.Category)
            .HasColumnName("category")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        entity.Property(notification => notification.SourceKey)
            .HasColumnName("source_key")
            .HasMaxLength(160)
            .IsRequired();
        entity.Property(notification => notification.Title)
            .HasColumnName("title")
            .HasMaxLength(100)
            .IsRequired();
        entity.Property(notification => notification.Body)
            .HasColumnName("body")
            .HasMaxLength(240)
            .IsRequired();
        entity.Property(notification => notification.DeepLink)
            .HasColumnName("deep_link")
            .HasMaxLength(80)
            .IsRequired();
        entity.Property(notification => notification.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone");
        entity.Property(notification => notification.ReadAt)
            .HasColumnName("read_at")
            .HasColumnType("timestamp with time zone");
        entity.HasIndex(notification => new
            {
                notification.AccountId,
                notification.SourceKey,
            })
            .IsUnique()
            .HasDatabaseName("UX_user_notifications_account_source");
        entity.HasIndex(notification => new
            {
                notification.AccountId,
                notification.CreatedAt,
                notification.Id,
            })
            .HasDatabaseName("IX_user_notifications_account_created");
        entity.HasOne<Domain.Users.UserAccount>()
            .WithMany()
            .HasForeignKey(notification => notification.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
