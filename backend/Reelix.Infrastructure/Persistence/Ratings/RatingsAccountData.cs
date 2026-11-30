using Microsoft.EntityFrameworkCore;
using Reelix.Application.Authentication;
using Reelix.Domain.Ratings;

namespace Reelix.Infrastructure.Persistence.Ratings;

/// <summary>
/// Ratings' share of the account export and erasure (spec 0027, R10): the private ratings and
/// comments are erased; the public ones stay, with no profile left to name their author, so they
/// are shown as anonymous.
/// </summary>
public sealed class RatingsAccountData(ReelixDbContext dbContext) : IAccountDataContributor
{
    public string Section => "ratings";

    public async Task<object> ExportAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var ratings = await dbContext.UserRatings.AsNoTracking()
            .Where(item => item.AccountId == accountId)
            .OrderBy(item => item.CreatedAt)
            .Select(item => new
            {
                item.TargetId,
                TargetType = item.TargetType.ToString(),
                item.SeriesId,
                item.Value,
                Audience = item.Audience.ToString(),
                item.CreatedAt,
                item.UpdatedAt,
            })
            .ToArrayAsync(cancellationToken);
        var comments = await dbContext.UserComments.AsNoTracking()
            .Where(item => item.AccountId == accountId)
            .OrderBy(item => item.CreatedAt)
            .Select(item => new
            {
                item.TargetId,
                TargetType = item.TargetType.ToString(),
                item.SeriesId,
                item.Content,
                item.ContainsSpoiler,
                Audience = item.Audience.ToString(),
                item.CreatedAt,
                item.UpdatedAt,
            })
            .ToArrayAsync(cancellationToken);
        return new { ratings, comments };
    }

    public async Task EraseAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await dbContext.UserComments
            .Where(item => item.AccountId == accountId && item.Audience != ReviewAudience.Public)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.UserRatings
            .Where(item => item.AccountId == accountId && item.Audience != ReviewAudience.Public)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
