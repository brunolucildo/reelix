namespace Reelix.Application.Ratings;

/// <summary>False when the comment does not exist or belongs to another account (404).</summary>
public sealed record DeleteCommentResult(bool Deleted);
