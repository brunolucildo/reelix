namespace Reelix.Application.Tracking;

public sealed record GetPendingEpisodesResult(IReadOnlyList<PendingEpisode> Episodes);
