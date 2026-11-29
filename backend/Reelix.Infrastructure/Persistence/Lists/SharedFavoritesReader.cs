using Microsoft.EntityFrameworkCore;
using Reelix.Application.Lists;

namespace Reelix.Infrastructure.Persistence.Lists;

/// <summary>Reads an account's favorites for Social, in the order the friend profile shows them.</summary>
public sealed class SharedFavoritesReader(ReelixDbContext dbContext) : ISharedFavoritesReader
{
    public async Task<IReadOnlyList<FavoriteTitleEntry>> GetFavoritesAsync(
        Guid accountId,
        int limit,
        CancellationToken cancellationToken) =>
        await dbContext.UserFavoriteTitles
            .AsNoTracking()
            .Where(favorite => favorite.AccountId == accountId)
            .OrderBy(favorite => favorite.ContentType)
            .ThenBy(favorite => favorite.TitleId)
            .Take(limit)
            .Select(favorite => new FavoriteTitleEntry(favorite.TitleId, favorite.ContentType))
            .ToArrayAsync(cancellationToken);
}
