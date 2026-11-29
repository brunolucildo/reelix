using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Catalog;
using Reelix.Domain.Social;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Catalog;

/// <summary>EF Core mapping of <c>ExternalCatalogReference</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class ExternalCatalogReferenceConfiguration : IEntityTypeConfiguration<ExternalCatalogReference>
{
    public void Configure(EntityTypeBuilder<ExternalCatalogReference> entity)
    {
        entity.ToTable("catalog_external_references");
        entity.HasKey(reference => reference.Id);
        entity.Property(reference => reference.Id).HasColumnName("id");
        entity.Property(reference => reference.Provider)
            .HasColumnName("provider")
            .HasMaxLength(20)
            .IsRequired();
        entity.Property(reference => reference.ExternalId)
            .HasColumnName("external_id")
            .HasMaxLength(64)
            .IsRequired();
        entity.Property(reference => reference.ContentType)
            .HasColumnName("content_type")
            .HasMaxLength(20)
            .IsRequired();
        entity.Property(reference => reference.RuntimeMinutes)
            .HasColumnName("runtime_minutes");
        entity.Property(reference => reference.MetadataUpdatedAt)
            .HasColumnName("metadata_updated_at")
            .HasColumnType("timestamp with time zone");
        entity.Property(reference => reference.MetadataVersion)
            .HasColumnName("metadata_version")
            .HasDefaultValue(0)
            .IsRequired();
        entity.Property(reference => reference.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        entity.HasIndex(reference => new
        {
            reference.Provider,
            reference.ExternalId,
            reference.ContentType,
        })
            .HasDatabaseName("UX_catalog_external_references_external_key")
            .IsUnique();
    }
}
