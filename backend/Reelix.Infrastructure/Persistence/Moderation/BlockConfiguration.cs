using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reelix.Domain.Moderation;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Moderation;

/// <summary>EF Core mapping of <c>Block</c> (spec 0030).</summary>
public sealed class BlockConfiguration : IEntityTypeConfiguration<Block>
{
    public void Configure(EntityTypeBuilder<Block> entity)
    {
        entity.ToTable("blocks", table =>
            table.HasCheckConstraint("CK_blocks_distinct_accounts", "blocker_account_id <> blocked_account_id"));
        entity.HasKey(block => block.Id);
        entity.Property(block => block.Id).HasColumnName("id");
        entity.Property(block => block.BlockerAccountId).HasColumnName("blocker_account_id");
        entity.Property(block => block.BlockedAccountId).HasColumnName("blocked_account_id");
        entity.Property(block => block.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone");
        entity.HasIndex(block => new { block.BlockerAccountId, block.BlockedAccountId })
            .IsUnique()
            .HasDatabaseName("UX_blocks_pair");
        entity.HasIndex(block => block.BlockedAccountId).HasDatabaseName("IX_blocks_blocked");
        entity.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(block => block.BlockerAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(block => block.BlockedAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
