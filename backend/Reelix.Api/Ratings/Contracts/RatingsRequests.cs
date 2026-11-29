using Reelix.Application.Ratings;

namespace Reelix.Api.Ratings.Contracts;

/// <summary>Body of <c>PUT /api/v1/ratings/{targetType}/{targetId}</c>; <c>audience</c> accepts the name in any case or its number.</summary>
public sealed record UpsertRatingRequest(
    decimal Score,
    RatingAudience Audience,
    Guid? SeriesId = null);

/// <summary>Body of <c>POST /api/v1/comments/{targetType}/{targetId}</c> and <c>PUT /api/v1/comments/{commentId}</c>.</summary>
public sealed record CommentRequest(
    string Content,
    bool ContainsSpoiler,
    RatingAudience Audience,
    bool RequestAutomatedAnalysis,
    Guid? SeriesId = null);
