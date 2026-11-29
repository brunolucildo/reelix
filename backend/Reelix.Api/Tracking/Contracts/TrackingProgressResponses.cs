using Reelix.Application.Tracking;

namespace Reelix.Api.Tracking.Contracts;

/// <summary>HTTP contract of <c>GET /api/v1/tracking/series/{seriesId}/progress</c>.</summary>
public sealed record SeriesProgressResponse(
    Guid SeriesId,
    int WatchedEpisodeCount,
    int? AvailableEpisodeCount,
    decimal? ProgressPercentage,
    bool? IsComplete,
    int? PendingEpisodeCount)
{
    public static SeriesProgressResponse From(SeriesProgress progress) =>
        new(
            progress.SeriesId,
            progress.WatchedEpisodeCount,
            progress.AvailableEpisodeCount,
            progress.ProgressPercentage,
            progress.IsComplete,
            progress.PendingEpisodeCount);
}

/// <summary>HTTP contract of <c>GET /api/v1/tracking/series/{seriesId}/seasons/{seasonNumber}/progress</c>.</summary>
public sealed record SeasonProgressResponse(
    Guid SeriesId,
    Guid SeasonId,
    int SeasonNumber,
    int WatchedEpisodeCount,
    int AvailableEpisodeCount,
    int PendingEpisodeCount,
    decimal? ProgressPercentage,
    bool? IsComplete)
{
    public static SeasonProgressResponse From(SeasonProgress progress) =>
        new(
            progress.SeriesId,
            progress.SeasonId,
            progress.SeasonNumber,
            progress.WatchedEpisodeCount,
            progress.AvailableEpisodeCount,
            progress.PendingEpisodeCount,
            progress.ProgressPercentage,
            progress.IsComplete);
}

/// <summary>HTTP contract of an episode of <c>GET .../episodes/pending</c>.</summary>
public sealed record PendingEpisodeResponse(
    Guid EpisodeId,
    int? EpisodeNumber,
    string Title,
    DateOnly? ReleaseDate)
{
    public static IReadOnlyList<PendingEpisodeResponse> From(IReadOnlyList<PendingEpisode> episodes) =>
        episodes.Select(episode => new PendingEpisodeResponse(
            episode.EpisodeId,
            episode.EpisodeNumber,
            episode.Title,
            episode.ReleaseDate)).ToArray();
}
