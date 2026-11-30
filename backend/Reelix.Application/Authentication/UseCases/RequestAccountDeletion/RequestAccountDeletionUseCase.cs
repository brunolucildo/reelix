using Reelix.Application.Errors;

namespace Reelix.Application.Authentication;

/// <summary>
/// <c>POST /account/deletion</c> (spec 0027, R3): schedules the deletion 14 days ahead. Only a token
/// issued in the last five minutes is accepted: the app asks for the password again right before,
/// so a stolen or old session cannot start the deletion. Asking twice keeps the first date.
/// </summary>
public sealed class RequestAccountDeletionUseCase(IUserAccountRepository accounts, TimeProvider clock)
{
    /// <summary>How recent the sign-in must be for the request to be accepted.</summary>
    public static readonly TimeSpan RecentLoginWindow = TimeSpan.FromMinutes(5);

    public async Task<RequestAccountDeletionResult> ExecuteAsync(
        RequestAccountDeletionCommand command,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (command.TokenIssuedAt is not { } issuedAt ||
            issuedAt > now + TimeSpan.FromMinutes(1) ||
            now - issuedAt > RecentLoginWindow)
        {
            throw new RecentLoginRequiredError();
        }

        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        account.ScheduleDeletion(now);
        await accounts.SaveAsync(account, cancellationToken);
        return new RequestAccountDeletionResult(account.DeletionScheduledFor!.Value);
    }
}
