using Microsoft.EntityFrameworkCore;
using Reelix.Application.Authentication;

namespace Reelix.Infrastructure.Persistence.Authentication;

/// <summary>Locks an account row inside the transaction the caller opened on the same context.</summary>
public sealed class AccountLock(ReelixDbContext dbContext) : IAccountLock
{
    public async Task<bool> TryLockAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var account = await dbContext.UserAccounts
            .FromSqlInterpolated(
                $"SELECT * FROM public.user_accounts WHERE id = {accountId} FOR UPDATE")
            .ToArrayAsync(cancellationToken);
        return account.Length > 0;
    }
}
