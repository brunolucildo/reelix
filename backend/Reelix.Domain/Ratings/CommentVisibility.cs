using System.Linq.Expressions;

namespace Reelix.Domain.Ratings;

/// <summary>
/// Who sees a comment and what of it. The expressions are applied by the database query (the
/// listing is paged by them); the masking rule is applied to a page already loaded.
/// </summary>
public static class CommentVisibility
{
    /// <summary>A listed comment: published and public, or the viewer's own (any state).</summary>
    public static Expression<Func<UserComment, bool>> ListedTo(Guid viewerAccountId) =>
        comment =>
            (comment.ModerationStatus == CommentModerationStatus.Published &&
             comment.Audience == ReviewAudience.Public) ||
            comment.AccountId == viewerAccountId;

    /// <summary>A comment whose text can be revealed: published, and public or the viewer's own.</summary>
    public static Expression<Func<UserComment, bool>> RevealableTo(Guid viewerAccountId) =>
        comment =>
            comment.ModerationStatus == CommentModerationStatus.Published &&
            (comment.Audience == ReviewAudience.Public || comment.AccountId == viewerAccountId);

    /// <summary>The text is hidden in a listing when the author or the analysis flagged a spoiler.</summary>
    public static bool IsMasked(bool containsSpoiler, bool possibleSpoiler) =>
        containsSpoiler || possibleSpoiler;
}
