using Reelix.Application.Authentication;

namespace Reelix.Application.Users;

/// <summary><c>PUT /onboarding/progress</c>: validates and saves the step, genres and favorites (<see cref="OnboardingRules"/>).</summary>
public sealed class SaveOnboardingProgressUseCase(
    IUserAccountRepository accounts,
    OnboardingRules rules,
    IUserPreferencesRepository preferences)
{
    public async Task<SaveOnboardingProgressResult> ExecuteAsync(
        SaveOnboardingProgressCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command.Progress);
        OnboardingRules.ValidateShape(command.Progress);
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        await rules.ValidateCatalogAsync(command.Progress, cancellationToken);
        await preferences.SaveProgressAsync(account.Id, command.Progress, cancellationToken);
        return new SaveOnboardingProgressResult(await preferences.GetOrCreateAsync(account.Id, cancellationToken));
    }
}
