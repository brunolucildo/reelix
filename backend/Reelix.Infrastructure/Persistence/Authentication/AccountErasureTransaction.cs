using Microsoft.EntityFrameworkCore;
using Reelix.Application.Authentication;

namespace Reelix.Infrastructure.Persistence.Authentication;

/// <summary>One database transaction around the erasure of every module (they share the scoped context).</summary>
public sealed class AccountErasureTransaction(ReelixDbContext dbContext) : IAccountErasureTransaction
{
    public async Task ExecuteAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await work(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
