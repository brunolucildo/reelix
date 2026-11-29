using Reelix.Domain.Users;

namespace Reelix.Application.Users;

/// <summary>The onboarding preferences of an account (genres and favorite titles).</summary>
public interface IUserPreferencesRepository
{
    /// <summary>The saved preferences, or null when the account never had a preferences row.</summary>
    Task<OnboardingPreferences?> GetExistingAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>The preferences, creating the row when missing (a write step).</summary>
    Task<OnboardingPreferences> GetOrCreateAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>Replaces the step, genres and favorites.</summary>
    Task SaveProgressAsync(Guid accountId, OnboardingProgress progress, CancellationToken cancellationToken);

    Task CompleteAsync(Guid accountId, CancellationToken cancellationToken);
}

/// <summary>The profile of an account.</summary>
public interface IUserProfileRepository
{
    /// <summary>The profile, or null when the account has none yet (never writes).</summary>
    Task<UserProfile?> FindAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>The profile, creating it when missing (a write step).</summary>
    Task<UserProfile> GetOrCreateAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>The profile when it is public; null otherwise.</summary>
    Task<UserProfile?> GetPublicAsync(Guid accountId, CancellationToken cancellationToken);

    Task SaveAsync(UserProfile profile, CancellationToken cancellationToken);
}
