namespace Reelix.Application.Authentication;

/// <summary>
/// The definitive deletion (spec 0027, R8 to R11), one cycle: for each account whose grace period
/// ended it removes the identity from Supabase first (so nobody can sign in and cancel while the
/// data is being erased), then erases every module's data and turns the account into an anonymous
/// tombstone in one transaction. A failure in one account does not stop the others and leaves the
/// account pending, so the next cycle retries it (every step is idempotent).
/// </summary>
public sealed class PurgeDeletedAccountsUseCase(
    IUserAccountRepository accounts,
    IEnumerable<IAccountDataContributor> contributors,
    IIdentityAccountRemover identity,
    IAccountErasureTransaction transaction,
    TimeProvider clock)
{
    private const int BatchSize = 20;

    public async Task<PurgeDeletedAccountsResult> ExecuteAsync(CancellationToken cancellationToken)
    {
        var due = await accounts.GetDueForPurgeAsync(clock.GetUtcNow(), BatchSize, cancellationToken);
        var ordered = contributors.OrderBy(contributor => contributor.Order).ToArray();
        var purged = 0;
        var failures = new List<PurgeFailure>();
        foreach (var account in due)
        {
            try
            {
                if (account.SupabaseUserId is { } supabaseUserId)
                {
                    await identity.RemoveAsync(supabaseUserId, cancellationToken);
                }

                await transaction.ExecuteAsync(
                    async token =>
                    {
                        foreach (var contributor in ordered)
                        {
                            await contributor.EraseAsync(account.Id, token);
                        }

                        account.Purge(clock.GetUtcNow());
                        await accounts.SaveAsync(account, token);
                    },
                    cancellationToken);
                purged++;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception error)
            {
                failures.Add(new PurgeFailure(account.Id, error));
            }
        }

        return new PurgeDeletedAccountsResult(purged, failures);
    }
}
