namespace Reelix.Application.Ratings;

/// <summary>How many comments the batch claimed, completed and recorded as failed.</summary>
public sealed record ProcessCommentModerationResult(int Claimed, int Completed, int Failed);
