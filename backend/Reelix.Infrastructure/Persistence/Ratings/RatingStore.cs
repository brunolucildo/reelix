using Microsoft.EntityFrameworkCore;
using Reelix.Application.Ratings;
using Reelix.Domain.Ratings;

namespace Reelix.Infrastructure.Persistence.Ratings;

/// <summary>Persists ratings and reads them back; it reads no table of another module.</summary>
public sealed class RatingStore(ReelixDbContext dbContext) : IRatingStore
{
    public async Task<StoredPage<StoredRating>> GetOwnPageAsync(
        Guid accountId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var ratings = dbContext.UserRatings.AsNoTracking().Where(rating => rating.AccountId == accountId);
        var count = await ratings.CountAsync(cancellationToken);
        var items = await ratings
            .OrderByDescending(rating => rating.UpdatedAt)
            .ThenByDescending(rating => rating.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(rating => new StoredRating(
                rating.Id,
                rating.TargetId,
                rating.TargetType,
                rating.SeriesId,
                rating.Value,
                rating.Audience,
                rating.CreatedAt,
                rating.UpdatedAt))
            .ToArrayAsync(cancellationToken);
        return new StoredPage<StoredRating>(items, count);
    }

    public async Task<RatingStatistics> GetStatisticsAsync(
        Guid viewerAccountId,
        Guid targetId,
        ReviewTargetType targetType,
        CancellationToken cancellationToken)
    {
        var publicRatings = dbContext.UserRatings.Where(rating =>
            rating.TargetId == targetId &&
            rating.TargetType == targetType &&
            rating.Audience == ReviewAudience.Public);
        var count = await publicRatings.CountAsync(cancellationToken);
        decimal? average = null;
        if (count > 0)
        {
            average = await publicRatings.AverageAsync(rating => rating.Value, cancellationToken);
        }

        var own = await dbContext.UserRatings
            .Where(rating =>
                rating.AccountId == viewerAccountId &&
                rating.TargetId == targetId &&
                rating.TargetType == targetType)
            .Select(rating => new StoredRating(
                rating.Id,
                rating.TargetId,
                rating.TargetType,
                rating.SeriesId,
                rating.Value,
                rating.Audience,
                rating.CreatedAt,
                rating.UpdatedAt))
            .SingleOrDefaultAsync(cancellationToken);
        return new RatingStatistics(average, count, own);
    }

    public Task UpsertAsync(UserRating rating, CancellationToken cancellationToken) =>
        dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO public.user_ratings
                (id, account_id, target_id, target_type, series_id, score, audience, created_at, updated_at)
            VALUES
                ({rating.Id}, {rating.AccountId}, {rating.TargetId},
                 {rating.TargetType.ToString().ToLowerInvariant()}, {rating.SeriesId},
                 {rating.Value}, {rating.Audience.ToString().ToLowerInvariant()},
                 {rating.CreatedAt}, {rating.UpdatedAt})
            ON CONFLICT (account_id, target_id)
            DO UPDATE SET
                score = EXCLUDED.score,
                -- A rating the owner hid after a report stays private whatever the author sets (spec 0030, R12).
                audience = CASE WHEN public.user_ratings.hidden_by_moderator THEN 'private' ELSE EXCLUDED.audience END,
                updated_at = EXCLUDED.updated_at
            """,
            cancellationToken);

    public async Task DeleteAsync(
        Guid accountId,
        Guid targetId,
        ReviewTargetType targetType,
        CancellationToken cancellationToken) =>
        await dbContext.UserRatings
            .Where(rating =>
                rating.AccountId == accountId &&
                rating.TargetId == targetId &&
                rating.TargetType == targetType)
            .ExecuteDeleteAsync(cancellationToken);
}
