using Microsoft.EntityFrameworkCore;
using Npgsql;
using Reelix.Application.Authentication;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Authentication;

public sealed class UserAccountRepository(ReelixDbContext dbContext, TimeProvider clock)
    : IUserAccountRepository
{
    public Task<UserAccount?> FindAsync(
        Guid supabaseUserId,
        CancellationToken cancellationToken) =>
        dbContext.UserAccounts
            .SingleOrDefaultAsync(
                account => account.SupabaseUserId == supabaseUserId,
                cancellationToken);

    public async Task<UserAccount> EnsureAsync(
        Guid supabaseUserId,
        CancellationToken cancellationToken)
    {
        var existing = await FindAsync(supabaseUserId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var account = UserAccount.Create(supabaseUserId, clock.GetUtcNow());
        dbContext.UserAccounts.Add(account);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return account;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
            })
        {
            dbContext.Entry(account).State = EntityState.Detached;
            return await dbContext.UserAccounts.SingleAsync(
                candidate => candidate.SupabaseUserId == supabaseUserId,
                cancellationToken);
        }
    }

    public Task<UserAccount?> FindByIdAsync(Guid accountId, CancellationToken cancellationToken) =>
        dbContext.UserAccounts.SingleOrDefaultAsync(account => account.Id == accountId, cancellationToken);

    public async Task<IReadOnlyList<UserAccount>> GetDueForPurgeAsync(
        DateTimeOffset now,
        int limit,
        CancellationToken cancellationToken) =>
        await dbContext.UserAccounts
            .Where(account =>
                account.PurgedAt == null &&
                account.DeletionScheduledFor != null &&
                account.DeletionScheduledFor <= now)
            .OrderBy(account => account.DeletionScheduledFor)
            .ThenBy(account => account.Id)
            .Take(limit)
            .ToArrayAsync(cancellationToken);

    public Task SaveAsync(UserAccount account, CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
