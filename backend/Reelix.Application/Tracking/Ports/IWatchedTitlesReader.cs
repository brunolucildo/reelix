namespace Reelix.Application.Tracking;

/// <summary>A title an account marked as watched.</summary>
public sealed record WatchedTitle(Guid TargetId, bool IsMovie, Guid? SeriesId);

/// <summary>
/// Port exposed by Tracking to Gamification: what accounts watched, optionally within
/// <c>[from, to)</c> by the watched-at instant.
/// </summary>
public interface IWatchedTitlesReader
{
    Task<IReadOnlyList<WatchedTitle>> GetWatchedAsync(
        Guid accountId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken);

    /// <summary>Movies watched per account; accounts with none are absent.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountMoviesWatchedAsync(
        IReadOnlyCollection<Guid> accountIds,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken);
}
