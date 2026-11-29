using Microsoft.EntityFrameworkCore;
using Reelix.Application.Catalog;
using Reelix.Application.Lists;
using Reelix.Domain.Users;
using static Reelix.Infrastructure.Persistence.Lists.ListsPersistenceErrors;

namespace Reelix.Infrastructure.Persistence.Lists;

/// <summary><c>user_watchlist_titles</c> of an account (page enriched with the catalog reference through the Catalog port).</summary>
public sealed class WatchlistTitlesRepository(
    ReelixDbContext dbContext,
    ICatalogTitleExistence catalog,
    ICatalogReferenceReader references,
    TimeProvider clock) : IWatchlistTitles
{
    public async Task<PagedTitleList> GetPageAsync(
        Guid accountId,
        int page,
        int pageSize,
        bool oldestFirst,
        CancellationToken cancellationToken)
    {
        var watchlist = dbContext.Set<UserWatchlistTitle>()
            .Where(title => title.AccountId == accountId);
        var totalCount = await watchlist.CountAsync(cancellationToken);
        var ordered = oldestFirst
            ? watchlist.OrderBy(title => title.AddedAt).ThenBy(title => title.TitleId)
            : watchlist.OrderByDescending(title => title.AddedAt).ThenBy(title => title.TitleId);
        var rows = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(title => new ListedRow(title.TitleId, title.ContentType, title.AddedAt, null))
            .ToArrayAsync(cancellationToken);
        var items = await rows.WithReferencesAsync(references, cancellationToken);
        return new PagedTitleList(items, page, pageSize, totalCount);
    }

    public async Task<bool> AddAsync(
        Guid accountId,
        Guid titleId,
        string contentType,
        CancellationToken cancellationToken)
    {
        var item = UserWatchlistTitle.Create(accountId, titleId, contentType, clock.GetUtcNow());
        dbContext.Set<UserWatchlistTitle>().Add(item);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            dbContext.Entry(item).State = EntityState.Detached;
            return false;
        }
        catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
        {
            dbContext.Entry(item).State = EntityState.Detached;
            if (!await catalog.ExistsAsync(titleId, ListedContentType.ToReferenceType(contentType), cancellationToken))
            {
                throw new CatalogTitleNotFoundException();
            }

            throw;
        }
    }

    public async Task RemoveAsync(
        Guid accountId,
        Guid titleId,
        CancellationToken cancellationToken)
    {
        await dbContext.Set<UserWatchlistTitle>()
            .Where(item => item.AccountId == accountId && item.TitleId == titleId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
