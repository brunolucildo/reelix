namespace Reelix.Application.Lists;

/// <summary>The titles inside a private list of an account.</summary>
public interface ICustomListTitles
{
    Task<ListItemAddResult> AddAsync(
        Guid accountId,
        Guid listId,
        Guid titleId,
        string contentType,
        CancellationToken cancellationToken);

    /// <summary>False when the account has no such list.</summary>
    Task<bool> RemoveAsync(
        Guid accountId,
        Guid listId,
        Guid titleId,
        CancellationToken cancellationToken);

    Task<ListReorderResult> ReorderAsync(
        Guid accountId,
        Guid listId,
        IReadOnlyList<Guid> titleIds,
        CancellationToken cancellationToken);
}
