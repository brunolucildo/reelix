using Microsoft.EntityFrameworkCore;
using Reelix.Application.Authentication;

namespace Reelix.Infrastructure.Persistence.Authentication;

/// <summary>The accounts with a scheduled or completed deletion (spec 0027, R5).</summary>
public sealed class InactiveAccountDirectory(ReelixDbContext dbContext) : IInactiveAccountDirectory
{
    public async Task<IReadOnlySet<Guid>> GetInactiveAsync(
        IReadOnlyCollection<Guid> accountIds,
        CancellationToken cancellationToken)
    {
        var ids = accountIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return new HashSet<Guid>();
        }

        var inactive = await dbContext.UserAccounts.AsNoTracking()
            .Where(account =>
                ids.Contains(account.Id) &&
                (account.DeletionScheduledFor != null || account.PurgedAt != null))
            .Select(account => account.Id)
            .ToArrayAsync(cancellationToken);
        return inactive.ToHashSet();
    }
}
