namespace Reelix.Application.Lists;

/// <summary>The watchlist of an account.</summary>
public interface IWatchlistTitles
{
    Task<PagedTitleList> GetPageAsync(
        Guid accountId,
        int page,
        int pageSize,
        bool oldestFirst,
        CancellationToken cancellationToken);

    /// <summary>Adds the title; false when it was already in the watchlist.</summary>
    Task<bool> AddAsync(
        Guid accountId,
        Guid titleId,
        string contentType,
        CancellationToken cancellationToken);

    Task RemoveAsync(Guid accountId, Guid titleId, CancellationToken cancellationToken);
}
