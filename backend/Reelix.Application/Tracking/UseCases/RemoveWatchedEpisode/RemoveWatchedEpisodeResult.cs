namespace Reelix.Application.Tracking;

/// <summary>True when a record was removed (the route answers 204 either way).</summary>
public sealed record RemoveWatchedEpisodeResult(bool Removed);
