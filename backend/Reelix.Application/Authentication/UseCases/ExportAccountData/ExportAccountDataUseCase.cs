namespace Reelix.Application.Authentication;

/// <summary>
/// <c>GET /account/export</c> (spec 0027, R1): the data of the caller, gathered from the modules
/// through <see cref="IAccountDataContributor"/>. A new account exports empty sections, never an error.
/// </summary>
public sealed class ExportAccountDataUseCase(
    IUserAccountRepository accounts,
    IEnumerable<IAccountDataContributor> contributors,
    TimeProvider clock)
{
    public async Task<ExportAccountDataResult> ExecuteAsync(
        ExportAccountDataQuery query,
        CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(query.SubjectId, cancellationToken);
        var sections = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var contributor in contributors)
        {
            sections[contributor.Section] = await contributor.ExportAsync(account.Id, cancellationToken);
        }

        return new ExportAccountDataResult(
            clock.GetUtcNow(),
            new ExportedAccount(account.Id, query.Email, account.CreatedAt, account.DeletionScheduledFor),
            sections);
    }
}
