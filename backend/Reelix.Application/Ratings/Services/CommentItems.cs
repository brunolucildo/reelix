using Reelix.Application.Users;
using Reelix.Domain.Ratings;
using Reelix.Domain.Users;

namespace Reelix.Application.Ratings;

/// <summary>
/// Builds what a viewer sees of a comment: the author is "Você" (or the own display name) for the
/// viewer's own comments and the public display name, or the anonymous name, for the others; the
/// avatar shows only for the own comments or a public profile; flagged text is masked.
/// </summary>
internal static class CommentItems
{
    public const string Self = "Você";

    /// <summary>A comment the caller just wrote: always "Você", without avatar.</summary>
    public static CommentItem Written(UserComment comment) =>
        Build(comment, Self, isOwn: true, avatarKey: null);

    public static CommentItem Listed(UserComment comment, Guid viewerAccountId, ProfileCard? author)
    {
        var isOwn = comment.AccountId == viewerAccountId;
        var authorName = isOwn
            ? author?.DisplayName ?? Self
            : author is { ProfileIsPublic: true, DisplayName: not null }
                ? author.DisplayName
                : DisplayNamePolicy.Anonymous;
        var avatarKey = author is not null && (isOwn || author.ProfileIsPublic) ? author.AvatarKey : null;
        return Build(comment, authorName, isOwn, avatarKey);
    }

    private static CommentItem Build(UserComment comment, string authorName, bool isOwn, string? avatarKey) =>
        new(
            comment.Id,
            comment.TargetId,
            comment.TargetType.ToApplication(),
            comment.SeriesId,
            authorName,
            CommentVisibility.IsMasked(comment.ContainsSpoiler, comment.PossibleSpoiler) ? null : comment.Content,
            comment.ContainsSpoiler,
            comment.PossibleSpoiler,
            comment.Audience.ToApplication(),
            comment.ModerationStatus.ToApplication(),
            isOwn,
            comment.CreatedAt,
            comment.UpdatedAt,
            avatarKey);
}
