using Reelix.Application.Catalog;
using Reelix.Domain.Ratings;

namespace Reelix.Application.Ratings;

/// <summary>Translates between the Domain enums and their Application mirrors (same names and values).</summary>
internal static class RatingsMapping
{
    public static ReviewTargetType ToDomain(this RatingTargetType type) => (ReviewTargetType)(int)type;

    public static RatingTargetType ToApplication(this ReviewTargetType type) => (RatingTargetType)(int)type;

    public static ReviewAudience ToDomain(this RatingAudience audience) => (ReviewAudience)(int)audience;

    public static RatingAudience ToApplication(this ReviewAudience audience) => (RatingAudience)(int)audience;

    public static CommentModerationState ToApplication(this CommentModerationStatus status) =>
        (CommentModerationState)(int)status;

    public static CatalogReferenceType ToCatalogType(this RatingTargetType type) => type switch
    {
        RatingTargetType.Movie => CatalogReferenceType.Movie,
        RatingTargetType.Series => CatalogReferenceType.Series,
        RatingTargetType.Episode => CatalogReferenceType.Episode,
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };

    public static OwnRating ToOwnRating(this StoredRating rating) =>
        new(rating.Id, rating.Score, rating.Audience.ToApplication(), rating.CreatedAt, rating.UpdatedAt);

    public static RatingSummary ToSummary(this RatingStatistics statistics, Guid targetId, RatingTargetType targetType) =>
        new(targetId, targetType, statistics.AverageScore, statistics.PublicCount, statistics.Own?.ToOwnRating());
}
