using Reelix.Application.Authentication;

namespace Reelix.Application.Users;

/// <summary>
/// <c>GET /onboarding</c>: the saved onboarding choices. It never writes: without an account or a
/// preferences row the answer is what a new row holds (<see cref="OnboardingPreferences.NotStarted"/>).
/// </summary>
public sealed class GetOnboardingUseCase(
    IUserAccountRepository accounts,
    IUserPreferencesRepository preferences)
{
    public async Task<GetOnboardingResult> ExecuteAsync(GetOnboardingQuery query, CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        var saved = account is null ? null : await preferences.GetExistingAsync(account.Id, cancellationToken);
        return new GetOnboardingResult(saved ?? OnboardingPreferences.NotStarted);
    }
}
