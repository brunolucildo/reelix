namespace Reelix.Application.Ratings;

public sealed record UpsertRatingCommand(
    Guid SubjectId,
    Guid TargetId,
    RatingTargetType TargetType,
    decimal Score,
    RatingAudience Audience,
    Guid? SeriesId);
