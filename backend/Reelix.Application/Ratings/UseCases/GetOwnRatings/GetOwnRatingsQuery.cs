namespace Reelix.Application.Ratings;

public sealed record GetOwnRatingsQuery(Guid SubjectId, int Page, int PageSize);
