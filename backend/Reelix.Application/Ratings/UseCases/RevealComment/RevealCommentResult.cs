namespace Reelix.Application.Ratings;

/// <summary>The full text, or null when the caller may not see the comment (404).</summary>
public sealed record RevealCommentResult(RevealedComment? Comment);
