using Microsoft.EntityFrameworkCore;
using Reelix.Application.Common;
using Reelix.Application.Ratings;
using Reelix.Domain.Ratings;

namespace Reelix.Infrastructure.Persistence.Ratings;

/// <summary>The public rating activity Ratings exposes to the Social feed, per-account window joined in SQL.</summary>
public sealed class RatingActivityReader(ReelixDbContext dbContext) : IRatingActivityReader
{
    public async Task<IReadOnlyList<RatingActivity>> GetActivitiesAsync(
        IReadOnlyCollection<ActivityWindow> windows,
        TimelinePosition? before,
        int limit,
        CancellationToken cancellationToken)
    {
        if (windows.Count == 0)
        {
            return [];
        }

        var accountIds = windows.Select(window => window.AccountId).ToArray();
        var since = windows.Select(window => window.Since.ToUniversalTime()).ToArray();
        var ratings = dbContext.UserRatings
            .FromSqlInterpolated(
                $"""
                SELECT rating.*
                FROM public.user_ratings AS rating
                JOIN unnest({accountIds}, {since}) AS shared(account_id, since)
                  ON rating.account_id = shared.account_id
                WHERE rating.updated_at >= shared.since
                """)
            .AsNoTracking()
            .Where(rating => rating.Audience == ReviewAudience.Public);
        if (before is not null)
        {
            ratings = ratings.Where(rating =>
                rating.UpdatedAt < before.OccurredAt ||
                (rating.UpdatedAt == before.OccurredAt && rating.Id.CompareTo(before.Id) < 0));
        }

        return await ratings
            .OrderByDescending(rating => rating.UpdatedAt)
            .ThenByDescending(rating => rating.Id)
            .Take(limit)
            .Select(rating => new RatingActivity(
                rating.Id,
                rating.AccountId,
                rating.TargetId,
                rating.TargetType == ReviewTargetType.Movie
                    ? "movie"
                    : rating.TargetType == ReviewTargetType.Series
                        ? "series"
                        : "episode",
                rating.UpdatedAt))
            .ToArrayAsync(cancellationToken);
    }
}
