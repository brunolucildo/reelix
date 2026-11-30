using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reelix.Domain.Moderation;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Moderation;

/// <summary>EF Core mapping of <c>Report</c> (spec 0030).</summary>
public sealed class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> entity)
    {
        entity.ToTable("reports", table =>
        {
            table.HasCheckConstraint(
                "CK_reports_target_type",
                "target_type IN ('Comment', 'Profile', 'Rating')");
            table.HasCheckConstraint(
                "CK_reports_reason",
                "reason IN ('Spam', 'Harassment', 'Inappropriate', 'Spoiler', 'Other')");
            table.HasCheckConstraint("CK_reports_status", "status IN ('Open', 'Resolved', 'Dismissed')");
            table.HasCheckConstraint(
                "CK_reports_details_length",
                $"details IS NULL OR char_length(details) <= {ReportPolicy.MaxDetailsLength}");
        });
        entity.HasKey(report => report.Id);
        entity.Property(report => report.Id).HasColumnName("id");
        entity.Property(report => report.ReporterAccountId).HasColumnName("reporter_account_id");
        entity.Property(report => report.TargetType)
            .HasColumnName("target_type")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        entity.Property(report => report.TargetId).HasColumnName("target_id");
        entity.Property(report => report.TargetOwnerAccountId).HasColumnName("target_owner_account_id");
        entity.Property(report => report.Reason)
            .HasColumnName("reason")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        entity.Property(report => report.Details).HasColumnName("details").HasMaxLength(ReportPolicy.MaxDetailsLength);
        entity.Property(report => report.Snapshot).HasColumnName("snapshot").HasMaxLength(ReportPolicy.MaxSnapshotLength);
        entity.Property(report => report.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        entity.Property(report => report.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone");
        entity.Property(report => report.ClosedAt)
            .HasColumnName("closed_at")
            .HasColumnType("timestamp with time zone");
        // One open report per reporter and target (R4); a concurrent duplicate breaks this index.
        entity.HasIndex(report => new { report.ReporterAccountId, report.TargetType, report.TargetId })
            .IsUnique()
            .HasFilter("status = 'Open' AND reporter_account_id IS NOT NULL")
            .HasDatabaseName("UX_reports_open_per_reporter_target");
        entity.HasIndex(report => new { report.Status, report.CreatedAt, report.Id })
            .HasDatabaseName("IX_reports_status_created");
        entity.HasIndex(report => report.TargetOwnerAccountId).HasDatabaseName("IX_reports_target_owner");
        entity.HasIndex(report => report.ReporterAccountId).HasDatabaseName("IX_reports_reporter");
        entity.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(report => report.ReporterAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(report => report.TargetOwnerAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
