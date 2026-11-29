namespace Reelix.Application.Users;

/// <summary>The onboarding steps, in order; the names are the JSON values (camelCase).</summary>
public enum OnboardingStep
{
    Welcome,
    Genres,
    FavoriteMovies,
    FavoriteSeries,
    Review,
    Completed,
}

public sealed record OnboardingPreferences(
    bool IsComplete,
    OnboardingStep CurrentStep,
    IReadOnlyList<int> MovieGenreIds,
    IReadOnlyList<int> SeriesGenreIds,
    IReadOnlyList<Guid> FavoriteMovieIds,
    IReadOnlyList<Guid> FavoriteSeriesIds)
{
    /// <summary>What an account that never started the onboarding has.</summary>
    public static OnboardingPreferences NotStarted { get; } =
        new(false, OnboardingStep.Welcome, [], [], [], []);
}

/// <summary>The onboarding choices to save (a step in progress, genres and favorites).</summary>
public sealed record OnboardingProgress(
    OnboardingStep CurrentStep,
    IReadOnlyList<int> MovieGenreIds,
    IReadOnlyList<int> SeriesGenreIds,
    IReadOnlyList<Guid> FavoriteMovieIds,
    IReadOnlyList<Guid> FavoriteSeriesIds);

/// <summary>The caller's own profile, consents included.</summary>
public sealed record UserProfileData(
    string? DisplayName,
    string? Biography,
    string? AvatarUrl,
    bool ProfileIsPublic,
    bool FavoritesArePublic,
    bool WatchHistoryIsPublic,
    bool IsDiscoverable,
    bool WatchHistorySharedWithFriends,
    bool FavoritesSharedWithFriends,
    bool RatingsSharedWithFriends,
    string? AvatarKey)
{
    /// <summary>What an account without a profile row has: nothing set, nothing shared.</summary>
    public static UserProfileData Empty { get; } =
        new(null, null, null, false, false, false, false, false, false, false, null);
}

/// <summary>A public profile as anyone sees it; favorites only when the owner made them public.</summary>
public sealed record PublicUserProfileData(
    string? DisplayName,
    string? Biography,
    string? AvatarUrl,
    IReadOnlyList<Guid> FavoriteMovieIds,
    IReadOnlyList<Guid> FavoriteSeriesIds,
    string? AvatarKey);
