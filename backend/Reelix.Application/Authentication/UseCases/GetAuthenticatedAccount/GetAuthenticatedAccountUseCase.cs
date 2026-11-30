namespace Reelix.Application.Authentication;

/// <summary>
/// <c>GET /auth/me</c>: the caller's account. This is the documented provisioning point: the
/// account is created here (<c>Ensure</c>) on the first authenticated call.
/// </summary>
public sealed class GetAuthenticatedAccountUseCase(IUserAccountRepository accounts)
{
    public async Task<GetAuthenticatedAccountResult> ExecuteAsync(
        GetAuthenticatedAccountQuery query,
        CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(query.SubjectId, cancellationToken);
        return new GetAuthenticatedAccountResult(account.Id, query.Email, account.CreatedAt, account.DeletionScheduledFor);
    }
}
