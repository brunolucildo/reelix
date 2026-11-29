namespace Reelix.Application.Tracking;

public sealed record MarkMovieWatchedCommand(Guid SubjectId, Guid TitleId, DateTimeOffset? WatchedAt);
