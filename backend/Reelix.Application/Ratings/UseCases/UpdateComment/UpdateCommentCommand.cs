namespace Reelix.Application.Ratings;

public sealed record UpdateCommentCommand(
    Guid SubjectId,
    Guid CommentId,
    string Content,
    bool ContainsSpoiler,
    RatingAudience Audience,
    bool RequestAutomatedAnalysis);
