using Microsoft.EntityFrameworkCore;
using Reelix.Application.Authentication;

namespace Reelix.Infrastructure.Persistence.Users;

/// <summary>Users' share of the account export and erasure: profile, preferences and genres (spec 0027).</summary>
public sealed class UsersAccountData(ReelixDbContext dbContext) : IAccountDataContributor
{
    public string Section => "users";

    public async Task<object> ExportAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.UserProfiles.AsNoTracking()
            .Where(item => item.AccountId == accountId)
            .Select(item => new
            {
                item.DisplayName,
                item.Biography,
                item.AvatarKey,
                item.ProfileIsPublic,
                item.IsDiscoverable,
                item.FavoritesArePublic,
                item.WatchHistoryIsPublic,
                item.WatchHistorySharedWithFriends,
                item.WatchHistorySharedWithFriendsSince,
                item.FavoritesSharedWithFriends,
                item.RatingsSharedWithFriends,
                item.RatingsSharedWithFriendsSince,
            })
            .SingleOrDefaultAsync(cancellationToken);
        var preferences = await dbContext.UserPreferences.AsNoTracking()
            .Where(item => item.AccountId == accountId)
            .Select(item => new { item.CurrentStep, item.CompletedAt })
            .SingleOrDefaultAsync(cancellationToken);
        var genres = await dbContext.UserGenrePreferences.AsNoTracking()
            .Where(item => item.AccountId == accountId)
            .OrderBy(item => item.ContentType).ThenBy(item => item.GenreId)
            .Select(item => new { item.ContentType, item.GenreId })
            .ToArrayAsync(cancellationToken);
        return new { profile, onboarding = preferences, genres };
    }

    public async Task EraseAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await dbContext.UserGenrePreferences.Where(item => item.AccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.UserPreferences.Where(item => item.AccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.UserProfiles.Where(item => item.AccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
