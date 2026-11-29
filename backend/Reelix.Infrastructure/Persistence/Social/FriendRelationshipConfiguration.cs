using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Catalog;
using Reelix.Domain.Social;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Social;

/// <summary>EF Core mapping of <c>FriendRelationship</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class FriendRelationshipConfiguration : IEntityTypeConfiguration<FriendRelationship>
{
    public void Configure(EntityTypeBuilder<FriendRelationship> entity)
    {
        entity.ToTable("friend_relationships", table =>
        {
            table.HasCheckConstraint(
                "CK_friend_relationships_distinct_accounts",
                "first_account_id <> second_account_id");
            table.HasCheckConstraint(
                "CK_friend_relationships_canonical_order",
                "first_account_id < second_account_id");
            table.HasCheckConstraint(
                "CK_friend_relationships_participants",
                "(requester_account_id = first_account_id AND addressee_account_id = second_account_id) OR " +
                "(requester_account_id = second_account_id AND addressee_account_id = first_account_id)");
            table.HasCheckConstraint(
                "CK_friend_relationships_status",
                "status IN ('Pending', 'Accepted', 'Declined', 'Cancelled', 'Removed')");
        });
        entity.HasKey(relationship => relationship.Id);
        entity.Property(relationship => relationship.Id).HasColumnName("id");
        entity.Property(relationship => relationship.FirstAccountId).HasColumnName("first_account_id");
        entity.Property(relationship => relationship.SecondAccountId).HasColumnName("second_account_id");
        entity.Property(relationship => relationship.RequesterAccountId).HasColumnName("requester_account_id");
        entity.Property(relationship => relationship.AddresseeAccountId).HasColumnName("addressee_account_id");
        entity.Property(relationship => relationship.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        entity.Property(relationship => relationship.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone");
        entity.Property(relationship => relationship.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .IsConcurrencyToken();
        entity.HasIndex(relationship => new
            {
                relationship.FirstAccountId,
                relationship.SecondAccountId,
            })
            .IsUnique()
            .HasDatabaseName("UX_friend_relationships_pair");
        entity.HasIndex(relationship => new
            {
                relationship.AddresseeAccountId,
                relationship.Status,
                relationship.UpdatedAt,
            })
            .HasDatabaseName("IX_friend_relationships_incoming");
        entity.HasIndex(relationship => new
            {
                relationship.RequesterAccountId,
                relationship.Status,
                relationship.UpdatedAt,
            })
            .HasDatabaseName("IX_friend_relationships_outgoing");
        entity.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(relationship => relationship.FirstAccountId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(relationship => relationship.SecondAccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
