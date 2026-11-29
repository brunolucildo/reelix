using Microsoft.EntityFrameworkCore;
using Reelix.Application.Catalog;
using Reelix.Application.Lists;
using Reelix.Domain.Users;
using static Reelix.Infrastructure.Persistence.Lists.ListsPersistenceErrors;

namespace Reelix.Infrastructure.Persistence.Lists;

/// <summary><c>user_custom_list_titles</c> of a private list, always checked against the owning account.</summary>
public sealed class CustomListTitlesRepository(
    ReelixDbContext dbContext,
    ICatalogTitleExistence catalog,
    TimeProvider clock) : ICustomListTitles
{
    public async Task<ListItemAddResult> AddAsync(
        Guid accountId,
        Guid listId,
        Guid titleId,
        string contentType,
        CancellationToken cancellationToken)
    {
        if (!await ListExistsAsync(accountId, listId, cancellationToken))
        {
            return ListItemAddResult.ListNotFound;
        }

        var existing = await dbContext.Set<UserCustomListTitle>()
            .AnyAsync(item => item.ListId == listId && item.TitleId == titleId, cancellationToken);
        if (existing)
        {
            return ListItemAddResult.AlreadyExists;
        }

        var position = await dbContext.Set<UserCustomListTitle>()
            .Where(item => item.ListId == listId)
            .Select(item => (int?)item.Position)
            .MaxAsync(cancellationToken) ?? -1;
        var item = UserCustomListTitle.Create(
            listId,
            titleId,
            contentType,
            position + 1,
            clock.GetUtcNow());
        dbContext.Set<UserCustomListTitle>().Add(item);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return ListItemAddResult.Added;
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            dbContext.Entry(item).State = EntityState.Detached;
            return ListItemAddResult.AlreadyExists;
        }
        catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
        {
            dbContext.Entry(item).State = EntityState.Detached;
            if (!await catalog.ExistsAsync(titleId, ListedContentType.ToReferenceType(contentType), cancellationToken))
            {
                throw new CatalogTitleNotFoundException();
            }

            return ListItemAddResult.ListNotFound;
        }
    }

    public async Task<bool> RemoveAsync(
        Guid accountId,
        Guid listId,
        Guid titleId,
        CancellationToken cancellationToken)
    {
        if (!await ListExistsAsync(accountId, listId, cancellationToken))
        {
            return false;
        }

        await dbContext.Set<UserCustomListTitle>()
            .Where(item => item.ListId == listId && item.TitleId == titleId)
            .ExecuteDeleteAsync(cancellationToken);
        return true;
    }

    public async Task<ListReorderResult> ReorderAsync(
        Guid accountId,
        Guid listId,
        IReadOnlyList<Guid> titleIds,
        CancellationToken cancellationToken)
    {
        if (!await ListExistsAsync(accountId, listId, cancellationToken))
        {
            return ListReorderResult.ListNotFound;
        }

        var items = await dbContext.Set<UserCustomListTitle>()
            .Where(item => item.ListId == listId)
            .ToArrayAsync(cancellationToken);
        if (items.Length != titleIds.Count ||
            !items.Select(item => item.TitleId).ToHashSet().SetEquals(titleIds))
        {
            return ListReorderResult.TitlesChanged;
        }

        var byId = items.ToDictionary(item => item.TitleId);
        for (var position = 0; position < titleIds.Count; position++)
        {
            byId[titleIds[position]].MoveTo(position);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return await ListExistsAsync(accountId, listId, cancellationToken)
            ? ListReorderResult.Updated
            : ListReorderResult.ListNotFound;
    }

    private Task<bool> ListExistsAsync(Guid accountId, Guid listId, CancellationToken cancellationToken) =>
        dbContext.Set<UserCustomList>()
            .AnyAsync(list => list.AccountId == accountId && list.Id == listId, cancellationToken);
}
