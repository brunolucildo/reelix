namespace Reelix.Application.Tracking;

public sealed record GetTrackedSeriesQuery(Guid SubjectId, int Page, int PageSize);
