using Reelix.Application.Authentication;

namespace Reelix.Application.Users;

/// <summary><c>POST /onboarding/complete</c>: marks the onboarding as done (idempotent).</summary>
public sealed class CompleteOnboardingUseCase(
    IUserAccountRepository accounts,
    IUserPreferencesRepository preferences)
{
    public async Task<CompleteOnboardingResult> ExecuteAsync(
        CompleteOnboardingCommand command,
        CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        await preferences.CompleteAsync(account.Id, cancellationToken);
        return new CompleteOnboardingResult(await preferences.GetOrCreateAsync(account.Id, cancellationToken));
    }
}
