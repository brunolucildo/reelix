namespace Reelix.Application.Authentication;

/// <summary>
/// <c>POST /account/deletion/cancel</c> (spec 0027, R6): reactivates the account inside the grace
/// period. Without a pending deletion it does nothing, so repeating it is safe.
/// </summary>
public sealed class CancelAccountDeletionUseCase(IUserAccountRepository accounts)
{
    public async Task ExecuteAsync(CancelAccountDeletionCommand command, CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        if (account.DeletionScheduledFor is null)
        {
            return;
        }

        account.CancelDeletion();
        await accounts.SaveAsync(account, cancellationToken);
    }
}
