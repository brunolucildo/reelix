namespace Reelix.Application.Lists;

/// <summary>The favorite titles of an account.</summary>
public interface IFavoriteTitles
{
    Task<PagedTitleList> GetPageAsync(
        Guid accountId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    /// <summary>
    /// Adds the title; false when it was already a favorite. A title that vanished from the
    /// catalog meanwhile is a <see cref="CatalogTitleNotFoundException"/>.
    /// </summary>
    Task<bool> AddAsync(
        Guid accountId,
        Guid titleId,
        string contentType,
        CancellationToken cancellationToken);

    Task RemoveAsync(Guid accountId, Guid titleId, CancellationToken cancellationToken);
}
