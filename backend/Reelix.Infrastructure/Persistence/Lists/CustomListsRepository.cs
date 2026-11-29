using Microsoft.EntityFrameworkCore;
using Reelix.Application.Lists;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Lists;

/// <summary><c>user_custom_lists</c> of an account; a list of another account is never read or changed.</summary>
public sealed class CustomListsRepository(ReelixDbContext dbContext, TimeProvider clock) : ICustomLists
{
    public async Task<PagedCustomLists> GetPageAsync(
        Guid accountId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var lists = dbContext.Set<UserCustomList>()
            .Where(list => list.AccountId == accountId)
            .OrderByDescending(list => list.UpdatedAt)
            .ThenBy(list => list.Id);
        var totalCount = await lists.CountAsync(cancellationToken);
        var items = await lists
            .Select(list => new CustomListSummary(
                list.Id,
                list.Name,
                list.Description,
                list.CreatedAt,
                list.UpdatedAt,
                dbContext.Set<UserCustomListTitle>().Count(title => title.ListId == list.Id)))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(cancellationToken);
        return new PagedCustomLists(items, page, pageSize, totalCount);
    }

    public async Task<CustomListData?> GetAsync(
        Guid accountId,
        Guid listId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var list = await dbContext.Set<UserCustomList>()
            .Where(candidate => candidate.AccountId == accountId && candidate.Id == listId)
            .Select(candidate => new CustomListSummary(
                candidate.Id,
                candidate.Name,
                candidate.Description,
                candidate.CreatedAt,
                candidate.UpdatedAt,
                dbContext.Set<UserCustomListTitle>().Count(title => title.ListId == candidate.Id)))
            .SingleOrDefaultAsync(cancellationToken);
        if (list is null)
        {
            return null;
        }

        var titles = dbContext.Set<UserCustomListTitle>()
            .Where(title => title.ListId == listId);
        var totalCount = await titles.CountAsync(cancellationToken);
        var items = await (
                from title in titles
                join reference in dbContext.ExternalCatalogReferences
                    on title.TitleId equals reference.Id
                orderby title.Position, title.AddedAt, title.TitleId
                select new TitleListItem(
                    title.TitleId,
                    title.ContentType,
                    reference.Provider,
                    reference.ExternalId,
                    title.AddedAt,
                    title.Position))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(cancellationToken);
        return new CustomListData(list, new PagedTitleList(items, page, pageSize, totalCount));
    }

    public async Task<CustomListSummary> CreateAsync(
        Guid accountId,
        CustomListDraft draft,
        CancellationToken cancellationToken)
    {
        var list = UserCustomList.Create(
            accountId,
            draft.Name,
            draft.Description,
            clock.GetUtcNow());
        dbContext.Set<UserCustomList>().Add(list);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToSummary(list, 0);
    }

    public async Task<CustomListSummary?> UpdateAsync(
        Guid accountId,
        Guid listId,
        CustomListDraft draft,
        CancellationToken cancellationToken)
    {
        var list = await dbContext.Set<UserCustomList>()
            .SingleOrDefaultAsync(
                candidate => candidate.AccountId == accountId && candidate.Id == listId,
                cancellationToken);
        if (list is null)
        {
            return null;
        }

        list.Update(draft.Name, draft.Description, clock.GetUtcNow());
        await dbContext.SaveChangesAsync(cancellationToken);
        if (!await dbContext.Set<UserCustomList>()
                .AnyAsync(candidate => candidate.AccountId == accountId && candidate.Id == listId, cancellationToken))
        {
            return null;
        }

        var count = await dbContext.Set<UserCustomListTitle>()
            .CountAsync(title => title.ListId == listId, cancellationToken);
        return ToSummary(list, count);
    }

    public async Task<bool> DeleteAsync(
        Guid accountId,
        Guid listId,
        CancellationToken cancellationToken)
    {
        var deletedCount = await dbContext.Set<UserCustomList>()
            .Where(list => list.AccountId == accountId && list.Id == listId)
            .ExecuteDeleteAsync(cancellationToken);
        return deletedCount != 0;
    }

    private static CustomListSummary ToSummary(UserCustomList list, int totalCount) =>
        new(list.Id, list.Name, list.Description, list.CreatedAt, list.UpdatedAt, totalCount);
}
