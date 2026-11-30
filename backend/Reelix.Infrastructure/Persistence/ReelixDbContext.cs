using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Catalog;
using Reelix.Domain.Ratings;
using Reelix.Domain.Moderation;
using Reelix.Domain.Notifications;
using Reelix.Domain.Gamification;
using Reelix.Domain.Social;
using Reelix.Domain.Tracking;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence;

public sealed class ReelixDbContext(DbContextOptions<ReelixDbContext> options)
    : DbContext(options)
{
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    public DbSet<UserPreferences> UserPreferences => Set<UserPreferences>();

    public DbSet<UserGenrePreference> UserGenrePreferences => Set<UserGenrePreference>();

    public DbSet<UserFavoriteTitle> UserFavoriteTitles => Set<UserFavoriteTitle>();

    public DbSet<TrackingRecord> TrackingRecords => Set<TrackingRecord>();

    public DbSet<UserWatchlistTitle> UserWatchlistTitles => Set<UserWatchlistTitle>();

    public DbSet<UserCustomList> UserCustomLists => Set<UserCustomList>();

    public DbSet<UserCustomListTitle> UserCustomListTitles => Set<UserCustomListTitle>();

    public DbSet<ExternalCatalogReference> ExternalCatalogReferences =>
        Set<ExternalCatalogReference>();

    public DbSet<CatalogReferenceGenre> CatalogReferenceGenres => Set<CatalogReferenceGenre>();

    public DbSet<CatalogEpisodeSeries> CatalogEpisodeSeries => Set<CatalogEpisodeSeries>();

    public DbSet<UserRating> UserRatings => Set<UserRating>();

    public DbSet<UserComment> UserComments => Set<UserComment>();

    public DbSet<FriendRelationship> FriendRelationships => Set<FriendRelationship>();

    public DbSet<SocialEvent> SocialEvents => Set<SocialEvent>();

    public DbSet<NotificationPreferences> NotificationPreferences => Set<NotificationPreferences>();

    public DbSet<NotificationDevice> NotificationDevices => Set<NotificationDevice>();

    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();

    public DbSet<NotificationDelivery> NotificationDeliveries => Set<NotificationDelivery>();

    public DbSet<ProcessedNotificationEvent> ProcessedNotificationEvents =>
        Set<ProcessedNotificationEvent>();

    public DbSet<AchievementDefinition> AchievementDefinitions => Set<AchievementDefinition>();

    public DbSet<UserAchievement> UserAchievements => Set<UserAchievement>();

    public DbSet<GamificationPreferences> GamificationPreferences => Set<GamificationPreferences>();

    public DbSet<Report> Reports => Set<Report>();

    public DbSet<Block> Blocks => Set<Block>();

    /// <summary>
    /// Every mapping is an <see cref="IEntityTypeConfiguration{TEntity}"/> in the folder of the
    /// module that owns the table (<c>Persistence/&lt;Module&gt;</c>), loaded the same way.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ReelixDbContext).Assembly);
}
