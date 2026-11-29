namespace Reelix.Application.Ratings;

public sealed record CreateCommentCommand(
    Guid SubjectId,
    Guid TargetId,
    RatingTargetType TargetType,
    string Content,
    bool ContainsSpoiler,
    RatingAudience Audience,
    bool RequestAutomatedAnalysis,
    Guid? SeriesId);
