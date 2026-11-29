using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Catalog;
using Reelix.Domain.Social;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Users;

/// <summary>EF Core mapping of <c>UserFavoriteTitle</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class UserFavoriteTitleConfiguration : IEntityTypeConfiguration<UserFavoriteTitle>
{
    public void Configure(EntityTypeBuilder<UserFavoriteTitle> entity)
    {
        entity.ToTable("user_favorite_titles");
        entity.HasKey(favorite => new { favorite.AccountId, favorite.TitleId });
        entity.Property(favorite => favorite.AccountId).HasColumnName("account_id");
        entity.Property(favorite => favorite.TitleId).HasColumnName("title_id");
        entity.Property(favorite => favorite.ContentType)
            .HasColumnName("content_type")
            .HasMaxLength(20)
            .IsRequired();
        entity.HasOne<UserPreferences>()
            .WithMany(preferences => preferences.FavoriteTitles)
            .HasForeignKey(favorite => favorite.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<ExternalCatalogReference>()
            .WithMany()
            .HasForeignKey(favorite => favorite.TitleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
