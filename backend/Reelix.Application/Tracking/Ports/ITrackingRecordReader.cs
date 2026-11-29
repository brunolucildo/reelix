using Reelix.Domain.Tracking;

namespace Reelix.Application.Tracking;

/// <summary>Reads the watch records of an account.</summary>
public interface ITrackingRecordReader
{
    Task<TrackingRecord?> GetAsync(
        Guid accountId,
        Guid targetId,
        CancellationToken cancellationToken);

    /// <summary>A page of the history, without the catalog data (provider and external ids).</summary>
    Task<TrackingPage<TrackingHistoryEntry>> GetHistoryAsync(
        Guid accountId,
        TrackingItemType? type,
        int page,
        int pageSize,
        TrackingHistoryOrder order,
        CancellationToken cancellationToken);

    /// <summary>A page of the series with watched episodes, without the catalog data.</summary>
    Task<TrackingPage<TrackedSeries>> GetSeriesAsync(
        Guid accountId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<int> GetWatchedEpisodeCountAsync(
        Guid accountId,
        Guid seriesId,
        CancellationToken cancellationToken);

    Task<HashSet<Guid>> GetWatchedEpisodeIdsAsync(
        Guid accountId,
        Guid seriesId,
        IReadOnlyCollection<Guid> episodeIds,
        CancellationToken cancellationToken);
}
