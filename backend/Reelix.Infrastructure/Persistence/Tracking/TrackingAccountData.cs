using Microsoft.EntityFrameworkCore;
using Reelix.Application.Authentication;

namespace Reelix.Infrastructure.Persistence.Tracking;

/// <summary>Tracking's share of the account export and erasure: the watch history (spec 0027).</summary>
public sealed class TrackingAccountData(ReelixDbContext dbContext) : IAccountDataContributor
{
    public string Section => "tracking";

    public async Task<object> ExportAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var history = await dbContext.TrackingRecords.AsNoTracking()
            .Where(item => item.AccountId == accountId)
            .OrderBy(item => item.WatchedAt).ThenBy(item => item.Id)
            .Select(item => new { item.TargetId, ItemType = item.ItemType.ToString(), item.SeriesId, item.WatchedAt })
            .ToArrayAsync(cancellationToken);
        return new { history };
    }

    public Task EraseAsync(Guid accountId, CancellationToken cancellationToken) =>
        dbContext.TrackingRecords.Where(item => item.AccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken);
}
