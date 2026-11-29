using Microsoft.EntityFrameworkCore;
using Reelix.Application.Lists;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Lists;

/// <summary>Favorite and watchlist state of a set of titles for an account.</summary>
public sealed class TitleRelationStatusReader(ReelixDbContext dbContext) : ITitleRelationStatuses
{
    public async Task<IReadOnlyList<TitleRelationStatus>> GetAsync(
        Guid accountId,
        IReadOnlyCollection<Guid> titleIds,
        CancellationToken cancellationToken)
    {
        if (titleIds.Count == 0)
        {
            return [];
        }

        var favorites = await dbContext.UserFavoriteTitles
            .Where(item => item.AccountId == accountId && titleIds.Contains(item.TitleId))
            .Select(item => item.TitleId)
            .ToArrayAsync(cancellationToken);
        var watchlist = await dbContext.Set<UserWatchlistTitle>()
            .Where(item => item.AccountId == accountId && titleIds.Contains(item.TitleId))
            .Select(item => item.TitleId)
            .ToArrayAsync(cancellationToken);
        var favoriteIds = favorites.ToHashSet();
        var watchlistIds = watchlist.ToHashSet();

        return titleIds.Select(titleId => new TitleRelationStatus(
            titleId,
            favoriteIds.Contains(titleId),
            watchlistIds.Contains(titleId))).ToArray();
    }
}
