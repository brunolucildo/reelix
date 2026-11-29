using Reelix.Domain.Tracking;

namespace Reelix.Application.Tracking;

/// <summary>What a history entry tracks. Mirrors the Domain type, with the same names and order.</summary>
public enum TrackingEntryType
{
    Movie,
    Episode,
}

public enum TrackingHistoryOrder
{
    NewestFirst,
    OldestFirst,
}

public sealed record TrackingHistoryEntry(
    Guid Id,
    TrackingEntryType Type,
    Guid TargetId,
    Guid? SeriesId,
    DateTimeOffset WatchedAt,
    string? Provider = null,
    string? ExternalId = null,
    string? SeriesExternalId = null)
{
    public static TrackingHistoryEntry From(TrackingRecord record) =>
        new(
            record.Id,
            TrackingEntryTypes.From(record.ItemType),
            record.TargetId,
            record.SeriesId,
            record.WatchedAt);
}

public sealed record TrackingPage<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static TrackingPage<T> Empty(int page, int pageSize) => new([], page, pageSize, 0);
}

public sealed record TrackedSeries(
    Guid SeriesId,
    int WatchedEpisodeCount,
    string? Provider = null,
    string? ExternalId = null,
    Guid? LatestEpisodeId = null,
    IReadOnlyList<int>? KnownSeasonNumbers = null);

public sealed record SeriesProgress(
    Guid SeriesId,
    int WatchedEpisodeCount,
    int? AvailableEpisodeCount,
    decimal? ProgressPercentage,
    bool? IsComplete,
    int? PendingEpisodeCount = null);

public sealed record SeasonProgress(
    Guid SeriesId,
    Guid SeasonId,
    int SeasonNumber,
    int WatchedEpisodeCount,
    int AvailableEpisodeCount,
    int PendingEpisodeCount,
    decimal? ProgressPercentage,
    bool? IsComplete);

public sealed record PendingEpisode(
    Guid EpisodeId,
    int? EpisodeNumber,
    string Title,
    DateOnly? ReleaseDate);

/// <summary>Explicit translation between the Domain item type and its Application mirror.</summary>
public static class TrackingEntryTypes
{
    public static TrackingEntryType From(TrackingItemType type) => type switch
    {
        TrackingItemType.Movie => TrackingEntryType.Movie,
        TrackingItemType.Episode => TrackingEntryType.Episode,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown tracking item type."),
    };

    public static TrackingItemType ToDomain(TrackingEntryType type) => type switch
    {
        TrackingEntryType.Movie => TrackingItemType.Movie,
        TrackingEntryType.Episode => TrackingItemType.Episode,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown tracking entry type."),
    };
}
