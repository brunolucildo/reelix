namespace Reelix.Application.Ratings;

public sealed record GetCommentsQuery(
    Guid SubjectId,
    Guid TargetId,
    RatingTargetType TargetType,
    Guid? SeriesId,
    int Page,
    int PageSize);
