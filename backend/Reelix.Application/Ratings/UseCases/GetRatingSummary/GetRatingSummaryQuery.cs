namespace Reelix.Application.Ratings;

public sealed record GetRatingSummaryQuery(
    Guid SubjectId,
    Guid TargetId,
    RatingTargetType TargetType,
    Guid? SeriesId);
