namespace Reelix.Application.Ratings;

public sealed record DeleteCommentCommand(Guid SubjectId, Guid CommentId);
