using Microsoft.EntityFrameworkCore;
using Reelix.Application.Authentication;
using Reelix.Domain.Moderation;

namespace Reelix.Infrastructure.Persistence.Moderation;

/// <summary>
/// Moderation's share of the account export and erasure (spec 0030, R14). The export has the reports the
/// account made and the blocks it made, never reports against it nor the saved copy of anyone's content.
/// The erasure removes every block of the account (made and received), keeps the reports it made without
/// the link to the account and clears the saved copy of the content it authored.
/// </summary>
public sealed class ModerationAccountData(ReelixDbContext dbContext) : IAccountDataContributor
{
    public string Section => "moderation";

    public async Task<object> ExportAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var reports = await dbContext.Reports.AsNoTracking()
            .Where(item => item.ReporterAccountId == accountId)
            .OrderBy(item => item.CreatedAt).ThenBy(item => item.Id)
            .Select(item => new
            {
                TargetType = item.TargetType.ToString(),
                Reason = item.Reason.ToString(),
                item.Details,
                Status = item.Status.ToString(),
                item.CreatedAt,
            })
            .ToArrayAsync(cancellationToken);
        var blocks = await dbContext.Blocks.AsNoTracking()
            .Where(item => item.BlockerAccountId == accountId)
            .OrderBy(item => item.CreatedAt).ThenBy(item => item.Id)
            .Select(item => new { item.CreatedAt })
            .ToArrayAsync(cancellationToken);
        return new { reportsMade = reports, blocksMade = blocks.Length, blocks };
    }

    public async Task EraseAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await dbContext.Blocks
            .Where(item => item.BlockerAccountId == accountId || item.BlockedAccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.Reports
            .Where(item => item.ReporterAccountId == accountId)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.ReporterAccountId, (Guid?)null), cancellationToken);
        await dbContext.Reports
            .Where(item => item.TargetOwnerAccountId == accountId)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.Snapshot, (string?)null), cancellationToken);
    }
}
