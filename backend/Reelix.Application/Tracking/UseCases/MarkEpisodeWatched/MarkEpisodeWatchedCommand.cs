namespace Reelix.Application.Tracking;

public sealed record MarkEpisodeWatchedCommand(
    Guid SubjectId,
    Guid SeriesId,
    Guid EpisodeId,
    DateTimeOffset? WatchedAt);
