using Microsoft.EntityFrameworkCore;
using Reelix.Application.Catalog;
using Reelix.Application.Lists;
using Reelix.Domain.Users;
using static Reelix.Infrastructure.Persistence.Lists.ListsPersistenceErrors;

namespace Reelix.Infrastructure.Persistence.Lists;

/// <summary>
/// <c>user_favorite_titles</c> of an account. The page joins the catalog reference of each title
/// in the same query (provider and external id); a foreign key violation on insert is re-checked
/// with the Catalog existence port.
/// </summary>
public sealed class FavoriteTitlesRepository(
    ReelixDbContext dbContext,
    ICatalogTitleExistence catalog) : IFavoriteTitles
{
    public async Task<PagedTitleList> GetPageAsync(
        Guid accountId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var favorites = dbContext.UserFavoriteTitles
            .Where(favorite => favorite.AccountId == accountId);
        var totalCount = await favorites.CountAsync(cancellationToken);
        var items = await (
                from favorite in favorites
                join reference in dbContext.ExternalCatalogReferences
                    on favorite.TitleId equals reference.Id
                orderby favorite.TitleId
                select new TitleListItem(
                    favorite.TitleId,
                    favorite.ContentType.ToLower(),
                    reference.Provider,
                    reference.ExternalId,
                    null,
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
        var favorite = UserFavoriteTitle.Create(accountId, titleId, contentType);
        dbContext.UserFavoriteTitles.Add(favorite);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            dbContext.Entry(favorite).State = EntityState.Detached;
            return false;
        }
        catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
        {
            dbContext.Entry(favorite).State = EntityState.Detached;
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
        await dbContext.UserFavoriteTitles
            .Where(favorite => favorite.AccountId == accountId && favorite.TitleId == titleId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
