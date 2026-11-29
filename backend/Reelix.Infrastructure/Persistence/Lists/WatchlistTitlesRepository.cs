using Microsoft.EntityFrameworkCore;
using Reelix.Application.Catalog;
using Reelix.Application.Lists;
using Reelix.Domain.Users;
using static Reelix.Infrastructure.Persistence.Lists.ListsPersistenceErrors;

namespace Reelix.Infrastructure.Persistence.Lists;

/// <summary><c>user_watchlist_titles</c> of an account (page joined with the catalog reference).</summary>
public sealed class WatchlistTitlesRepository(
    ReelixDbContext dbContext,
    ICatalogTitleExistence catalog,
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
        var items = await (
                from title in ordered
                join reference in dbContext.ExternalCatalogReferences
                    on title.TitleId equals reference.Id
                select new TitleListItem(
                    title.TitleId,
                    title.ContentType,
                    reference.Provider,
                    reference.ExternalId,
                    title.AddedAt,
                    null))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(cancellationToken);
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
