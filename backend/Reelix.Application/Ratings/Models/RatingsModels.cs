namespace Reelix.Application.Ratings;

/// <summary>What a rating or comment is about. Mirrors the Domain enum with the same names and values (same JSON).</summary>
public enum RatingTargetType
{
    Movie,
    Series,
    Episode,
}

/// <summary>Who sees a rating or comment. Mirrors the Domain enum with the same names and values (same JSON).</summary>
public enum RatingAudience
{
    Private,
    Public,
}

/// <summary>Moderation state of a comment. Mirrors the Domain enum with the same names and values (same JSON).</summary>
public enum CommentModerationState
{
    Pending,
    Published,
    Blocked,
}

/// <summary>The caller's own rating of a target.</summary>
public sealed record OwnRating(
    Guid Id,
    decimal Score,
    RatingAudience Audience,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Public statistics of a target plus the caller's own rating.</summary>
public sealed record RatingSummary(
    Guid TargetId,
    RatingTargetType TargetType,
    decimal? AverageScore,
    int PublicCount,
    OwnRating? MyRating);

/// <summary>One of the caller's ratings with the catalog reference of its target (and series).</summary>
public sealed record OwnRatingEntry(
    Guid Id,
    Guid TargetId,
    RatingTargetType TargetType,
    decimal Score,
    RatingAudience Audience,
    DateTimeOffset UpdatedAt,
    string Provider,
    string ExternalId,
    string? SeriesExternalId);

public sealed record OwnRatingsPage(IReadOnlyList<OwnRatingEntry> Items, int Page, int PageSize, int TotalCount);

/// <summary>A comment as a viewer sees it: author name and avatar resolved, text masked when flagged.</summary>
public sealed record CommentItem(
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
    string? AuthorAvatarKey);

public sealed record PagedComments(
    IReadOnlyList<CommentItem> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record RevealedComment(Guid Id, string Content);

/// <summary>A comment claimed for spoiler analysis under a lease.</summary>
public sealed record ModerationWorkItem(
    Guid CommentId,
    string Content,
    int Version,
    Guid LeaseId);

/// <summary>The verdict of the spoiler classifier. It validates itself before it is applied.</summary>
public sealed record SpoilerClassification(
    bool PossibleSpoiler,
    decimal Confidence,
    string Reason)
{
    /// <summary>Confidence within 0–1 and a reason of 1–200 characters; otherwise the verdict is rejected.</summary>
    public void EnsureValid()
    {
        if (Confidence is < 0 or > 1 ||
            string.IsNullOrWhiteSpace(Reason) ||
            Reason.Length > 200)
        {
            throw new ArgumentException("A classificação de spoiler é inválida.", "classification");
        }
    }
}

/// <summary>A page of stored rows and the total count of rows that match.</summary>
public sealed record StoredPage<T>(IReadOnlyList<T> Items, int TotalCount);
