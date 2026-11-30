using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Catalog;
using Reelix.Domain.Social;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Authentication;

/// <summary>EF Core mapping of <c>UserAccount</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class UserAccountConfiguration : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> entity)
    {
        entity.ToTable("user_accounts");
        entity.HasKey(account => account.Id);
        entity.Property(account => account.Id).HasColumnName("id");
        entity.Property(account => account.SupabaseUserId)
            .HasColumnName("supabase_user_id");
        entity.Property(account => account.DeletionRequestedAt)
            .HasColumnName("deletion_requested_at")
            .HasColumnType("timestamp with time zone");
        entity.Property(account => account.DeletionScheduledFor)
            .HasColumnName("deletion_scheduled_for")
            .HasColumnType("timestamp with time zone");
        entity.Property(account => account.PurgedAt)
            .HasColumnName("purged_at")
            .HasColumnType("timestamp with time zone");
        entity.Property(account => account.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        // Unique among linked accounts; the tombstones of purged accounts have no link (NULLs do not collide).
        entity.HasIndex(account => account.SupabaseUserId)
            .HasDatabaseName("IX_user_accounts_supabase_user_id")
            .IsUnique();
        entity.HasIndex(account => account.DeletionScheduledFor)
            .HasDatabaseName("IX_user_accounts_deletion_scheduled_for")
            .HasFilter("deletion_scheduled_for IS NOT NULL AND purged_at IS NULL");
    }
}
