namespace Reelix.Application.Ratings;

/// <summary>The updated comment, or null when it does not exist or belongs to another account (404).</summary>
public sealed record UpdateCommentResult(CommentItem? Comment);
