using Reelix.Application.Ratings;

namespace Reelix.Api.Ratings.Contracts;

public sealed record OwnRatingResponse(
    Guid Id,
    decimal Score,
    RatingAudience Audience,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static OwnRatingResponse From(OwnRating rating) =>
        new(rating.Id, rating.Score, rating.Audience, rating.CreatedAt, rating.UpdatedAt);
}

/// <summary>Response of the rating summary routes (<c>GET</c> and <c>PUT /api/v1/ratings/{targetType}/{targetId}</c>).</summary>
public sealed record RatingSummaryResponse(
    Guid TargetId,
    RatingTargetType TargetType,
    decimal? AverageScore,
    int PublicCount,
    OwnRatingResponse? MyRating)
{
    public static RatingSummaryResponse From(RatingSummary summary) =>
        new(
            summary.TargetId,
            summary.TargetType,
            summary.AverageScore,
            summary.PublicCount,
            summary.MyRating is null ? null : OwnRatingResponse.From(summary.MyRating));
}

public sealed record OwnRatingEntryResponse(
    Guid Id,
    Guid TargetId,
    RatingTargetType TargetType,
    decimal Score,
    RatingAudience Audience,
    DateTimeOffset UpdatedAt,
    string Provider,
    string ExternalId,
    string? SeriesExternalId)
{
    public static OwnRatingEntryResponse From(OwnRatingEntry entry) =>
        new(
            entry.Id,
            entry.TargetId,
            entry.TargetType,
            entry.Score,
            entry.Audience,
            entry.UpdatedAt,
            entry.Provider,
            entry.ExternalId,
            entry.SeriesExternalId);
}

/// <summary>Response of <c>GET /api/v1/ratings/mine</c>.</summary>
public sealed record OwnRatingsPageResponse(
    IReadOnlyList<OwnRatingEntryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static OwnRatingsPageResponse From(OwnRatingsPage page) =>
        new(page.Items.Select(OwnRatingEntryResponse.From).ToArray(), page.Page, page.PageSize, page.TotalCount);
}

/// <summary>A comment as the caller sees it (listing, creation and update).</summary>
public sealed record CommentResponse(
    Guid Id,
    Guid TargetId,
    RatingTargetType TargetType,
    Guid? SeriesId,
    string AuthorName,
    string? Content,
    bool ContainsSpoiler,
    bool PossibleSpoiler,
    RatingAudience Audience,
    CommentModerationState ModerationStatus,
    bool IsOwn,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string? AuthorAvatarKey)
{
    public static CommentResponse From(CommentItem comment) =>
        new(
            comment.Id,
            comment.TargetId,
            comment.TargetType,
            comment.SeriesId,
            comment.AuthorName,
            comment.Content,
            comment.ContainsSpoiler,
            comment.PossibleSpoiler,
            comment.Audience,
            comment.ModerationStatus,
            comment.IsOwn,
            comment.CreatedAt,
            comment.UpdatedAt,
            comment.AuthorAvatarKey);
}

/// <summary>Response of <c>GET /api/v1/comments/{targetType}/{targetId}</c>.</summary>
public sealed record PagedCommentsResponse(
    IReadOnlyList<CommentResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static PagedCommentsResponse From(PagedComments page) =>
        new(page.Items.Select(CommentResponse.From).ToArray(), page.Page, page.PageSize, page.TotalCount);
}

/// <summary>Response of <c>POST /api/v1/comments/{commentId}/reveal</c>.</summary>
public sealed record RevealedCommentResponse(Guid Id, string Content)
{
    public static RevealedCommentResponse From(RevealedComment comment) => new(comment.Id, comment.Content);
}
