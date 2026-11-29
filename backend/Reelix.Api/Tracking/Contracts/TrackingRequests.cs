namespace Reelix.Api.Tracking.Contracts;

/// <summary>Body of <c>PUT /api/v1/tracking/movies/{titleId}</c>.</summary>
public sealed record MarkMovieWatchedRequest(DateTimeOffset? WatchedAt);

/// <summary>Body of <c>PUT /api/v1/tracking/series/{seriesId}/episodes/{episodeId}</c>.</summary>
public sealed record MarkEpisodeWatchedRequest(DateTimeOffset? WatchedAt);
