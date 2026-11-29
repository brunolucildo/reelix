namespace Reelix.Application.Tracking;

public sealed record GetWatchHistoryResult(TrackingPage<TrackingHistoryEntry> History);
