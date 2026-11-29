namespace Reelix.Application.Ratings;

public sealed record DeleteRatingCommand(Guid SubjectId, Guid TargetId, RatingTargetType TargetType);
