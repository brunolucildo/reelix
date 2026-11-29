namespace Reelix.Application.Tracking;

public sealed record RemoveWatchedEpisodeCommand(Guid SubjectId, Guid SeriesId, Guid EpisodeId);
