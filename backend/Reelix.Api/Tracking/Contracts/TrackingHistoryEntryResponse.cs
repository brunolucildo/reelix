using Reelix.Application.Tracking;

namespace Reelix.Api.Tracking.Contracts;

/// <summary>HTTP contract of a history entry (history page and the result of a mark).</summary>
public sealed record TrackingHistoryEntryResponse(
    Guid Id,
    TrackingEntryType Type,
    Guid TargetId,
    Guid? SeriesId,
    DateTimeOffset WatchedAt,
    string? Provider,
    string? ExternalId,
    string? SeriesExternalId)
{
    public static TrackingHistoryEntryResponse From(TrackingHistoryEntry entry) =>
        new(
            entry.Id,
            entry.Type,
            entry.TargetId,
            entry.SeriesId,
            entry.WatchedAt,
            entry.Provider,
            entry.ExternalId,
            entry.SeriesExternalId);
}

/// <summary>HTTP contract of a page of Tracking items.</summary>
public sealed record TrackingPageResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static TrackingPageResponse<T> From<TSource>(TrackingPage<TSource> page, Func<TSource, T> map) =>
        new(page.Items.Select(map).ToArray(), page.Page, page.PageSize, page.TotalCount);
}

/// <summary>HTTP contract of a series of <c>GET /api/v1/tracking/series</c>.</summary>
public sealed record TrackedSeriesResponse(
    Guid SeriesId,
    int WatchedEpisodeCount,
    string? Provider,
    string? ExternalId,
    Guid? LatestEpisodeId,
    IReadOnlyList<int>? KnownSeasonNumbers)
{
    public static TrackedSeriesResponse From(TrackedSeries series) =>
        new(
            series.SeriesId,
            series.WatchedEpisodeCount,
            series.Provider,
            series.ExternalId,
            series.LatestEpisodeId,
            series.KnownSeasonNumbers);
}
