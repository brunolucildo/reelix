namespace Reelix.Application.Tracking;

public sealed record RemoveWatchedMovieCommand(Guid SubjectId, Guid TitleId);
