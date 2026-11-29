namespace Reelix.Application.Tracking;

public sealed record GetWatchHistoryQuery(
    Guid SubjectId,
    TrackingEntryType? Type,
    int Page,
    int PageSize,
    TrackingHistoryOrder Order);
