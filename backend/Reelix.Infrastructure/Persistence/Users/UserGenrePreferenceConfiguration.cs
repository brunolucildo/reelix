using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Catalog;
using Reelix.Domain.Social;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Users;

/// <summary>EF Core mapping of <c>UserGenrePreference</c> (moved unchanged from <c>ReelixDbContext</c>, spec 0016).</summary>
public sealed class UserGenrePreferenceConfiguration : IEntityTypeConfiguration<UserGenrePreference>
{
    public void Configure(EntityTypeBuilder<UserGenrePreference> entity)
    {
        entity.ToTable("user_genre_preferences");
        entity.HasKey(preference => new
        {
            preference.AccountId,
            preference.ContentType,
            preference.GenreId,
        });
        entity.Property(preference => preference.AccountId).HasColumnName("account_id");
        entity.Property(preference => preference.ContentType)
            .HasColumnName("content_type")
            .HasMaxLength(20)
            .IsRequired();
        entity.Property(preference => preference.GenreId).HasColumnName("genre_id");
        entity.HasOne<UserPreferences>()
            .WithMany(preferences => preferences.GenrePreferences)
            .HasForeignKey(preference => preference.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
