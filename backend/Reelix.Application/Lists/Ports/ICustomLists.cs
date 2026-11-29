namespace Reelix.Application.Lists;

/// <summary>The private lists of an account; a list of another account is never visible.</summary>
public interface ICustomLists
{
    Task<PagedCustomLists> GetPageAsync(
        Guid accountId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    /// <summary>The list with a page of its titles, or null when the account has no such list.</summary>
    Task<CustomListData?> GetAsync(
        Guid accountId,
        Guid listId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<CustomListSummary> CreateAsync(
        Guid accountId,
        CustomListDraft draft,
        CancellationToken cancellationToken);

    /// <summary>The updated list, or null when the account has no such list.</summary>
    Task<CustomListSummary?> UpdateAsync(
        Guid accountId,
        Guid listId,
        CustomListDraft draft,
        CancellationToken cancellationToken);

    /// <summary>True when a list was deleted.</summary>
    Task<bool> DeleteAsync(
        Guid accountId,
        Guid listId,
        CancellationToken cancellationToken);
}
