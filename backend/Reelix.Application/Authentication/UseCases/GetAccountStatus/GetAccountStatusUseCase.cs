namespace Reelix.Application.Authentication;

/// <summary>
/// The status the request pipeline checks before any route except the account ones (spec 0027, R5).
/// It never writes: an account that does not exist yet is active.
/// </summary>
public sealed class GetAccountStatusUseCase(IUserAccountRepository accounts)
{
    public async Task<GetAccountStatusResult> ExecuteAsync(
        GetAccountStatusQuery query,
        CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        return new GetAccountStatusResult(account?.IsDeactivated ?? false, account?.DeletionScheduledFor);
    }
}
