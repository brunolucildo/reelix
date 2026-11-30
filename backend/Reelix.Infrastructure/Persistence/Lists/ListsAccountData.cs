using Microsoft.EntityFrameworkCore;
using Reelix.Application.Authentication;

namespace Reelix.Infrastructure.Persistence.Lists;

/// <summary>Lists' share of the account export and erasure: favorites, watchlist and custom lists (spec 0027).</summary>
public sealed class ListsAccountData(ReelixDbContext dbContext) : IAccountDataContributor
{
    public string Section => "lists";

    public async Task<object> ExportAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var favorites = await dbContext.UserFavoriteTitles.AsNoTracking()
            .Where(item => item.AccountId == accountId)
            .Select(item => new { item.TitleId, item.ContentType })
            .ToArrayAsync(cancellationToken);
        var watchlist = await dbContext.UserWatchlistTitles.AsNoTracking()
            .Where(item => item.AccountId == accountId)
            .OrderBy(item => item.AddedAt)
            .Select(item => new { item.TitleId, item.ContentType, item.AddedAt })
            .ToArrayAsync(cancellationToken);
        var lists = await dbContext.UserCustomLists.AsNoTracking()
            .Where(item => item.AccountId == accountId)
            .OrderBy(item => item.CreatedAt)
            .Select(list => new
            {
                list.Id,
                list.Name,
                list.Description,
                list.CreatedAt,
                list.UpdatedAt,
                Titles = dbContext.UserCustomListTitles
                    .Where(title => title.ListId == list.Id)
                    .OrderBy(title => title.Position)
                    .Select(title => new { title.TitleId, title.ContentType, title.Position, title.AddedAt })
                    .ToArray(),
            })
            .ToArrayAsync(cancellationToken);
        return new { favorites, watchlist, lists };
    }

    public async Task EraseAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await dbContext.UserCustomListTitles
            .Where(title => dbContext.UserCustomLists.Any(list => list.Id == title.ListId && list.AccountId == accountId))
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.UserCustomLists.Where(item => item.AccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.UserWatchlistTitles.Where(item => item.AccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.UserFavoriteTitles.Where(item => item.AccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
