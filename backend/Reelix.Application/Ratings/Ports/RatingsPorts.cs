using Reelix.Domain.Ratings;

namespace Reelix.Application.Ratings;

/// <summary>A stored rating, as the persistence knows it.</summary>
public sealed record StoredRating(
    Guid Id,
    Guid TargetId,
    ReviewTargetType TargetType,
    Guid? SeriesId,
    decimal Score,
    ReviewAudience Audience,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Public average and count of a target, and the viewer's own rating when there is one.</summary>
public sealed record RatingStatistics(decimal? AverageScore, int PublicCount, StoredRating? Own);

/// <summary>Ratings persistence: the caller's ratings, a target's statistics, upsert and delete.</summary>
public interface IRatingStore
{
    /// <summary>The account's ratings, most recently updated first (then by id).</summary>
    Task<StoredPage<StoredRating>> GetOwnPageAsync(
        Guid accountId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<RatingStatistics> GetStatisticsAsync(
        Guid viewerAccountId,
        Guid targetId,
        ReviewTargetType targetType,
        CancellationToken cancellationToken);

    /// <summary>Creates the rating or, when the account already rated the target, updates score and audience.</summary>
    Task UpsertAsync(UserRating rating, CancellationToken cancellationToken);

    Task DeleteAsync(
        Guid accountId,
        Guid targetId,
        ReviewTargetType targetType,
        CancellationToken cancellationToken);
}

/// <summary>Writes of comments owned by an account.</summary>
public interface ICommentStore
{
    Task AddAsync(UserComment comment, CancellationToken cancellationToken);

    /// <summary>The account's own comment, tracked for an update; null when absent or of another account.</summary>
    Task<UserComment?> FindOwnAsync(Guid accountId, Guid commentId, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>Deletes the account's own comment; false when absent or of another account.</summary>
    Task<bool> DeleteOwnAsync(Guid accountId, Guid commentId, CancellationToken cancellationToken);
}

/// <summary>Reads of comments a viewer may see (<see cref="CommentVisibility"/>).</summary>
public interface ICommentReader
{
    /// <summary>
    /// The comments listed to the viewer, newest first (then by id), without those of
    /// <paramref name="hiddenAuthorIds"/> (the people blocked in either direction, spec 0030).
    /// </summary>
    Task<StoredPage<UserComment>> GetListedPageAsync(
        Guid viewerAccountId,
        IReadOnlyCollection<Guid> hiddenAuthorIds,
        Guid targetId,
        ReviewTargetType targetType,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<UserComment?> FindRevealableAsync(
        Guid viewerAccountId,
        Guid commentId,
        CancellationToken cancellationToken);
}

/// <summary>The spoiler analysis queue: claim under a lease, then complete or record a failure.</summary>
public interface ICommentModerationQueue
{
    /// <summary>Claims pending comments in creation order, skipping rows locked by another worker.</summary>
    Task<IReadOnlyList<ModerationWorkItem>> ClaimAsync(
        int batchSize,
        DateTimeOffset now,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken);

    Task CompleteAsync(
        ModerationWorkItem workItem,
        bool possibleSpoiler,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    Task FailAsync(
        ModerationWorkItem workItem,
        int maxAttempts,
        DateTimeOffset retryAfter,
        CancellationToken cancellationToken);
}

/// <summary>Whether automated spoiler analysis is configured on the server.</summary>
public interface ICommentModerationConfiguration
{
    bool IsEnabled { get; }
}

/// <summary>
/// The external spoiler classifier. A failure of the provider (transport, invalid answer or
/// timeout) is reported as <see cref="CommentClassificationFailedException"/>.
/// </summary>
public interface ICommentSpoilerClassifier
{
    Task<SpoilerClassification> ClassifyAsync(
        string content,
        CancellationToken cancellationToken);
}
