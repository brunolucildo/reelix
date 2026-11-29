using Reelix.Application.Users;

namespace Reelix.Api.Users.Contracts;

/// <summary>Response of the onboarding routes.</summary>
public sealed record OnboardingPreferencesResponse(
    bool IsComplete,
    OnboardingStep CurrentStep,
    IReadOnlyList<int> MovieGenreIds,
    IReadOnlyList<int> SeriesGenreIds,
    IReadOnlyList<Guid> FavoriteMovieIds,
    IReadOnlyList<Guid> FavoriteSeriesIds)
{
    public static OnboardingPreferencesResponse From(OnboardingPreferences preferences) =>
        new(
            preferences.IsComplete,
            preferences.CurrentStep,
            preferences.MovieGenreIds,
            preferences.SeriesGenreIds,
            preferences.FavoriteMovieIds,
            preferences.FavoriteSeriesIds);
}

/// <summary>Response of <c>GET</c> and <c>PUT /api/v1/profile</c>.</summary>
public sealed record UserProfileResponse(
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
    public static UserProfileResponse From(UserProfileData profile) =>
        new(
            profile.DisplayName,
            profile.Biography,
            profile.AvatarUrl,
            profile.ProfileIsPublic,
            profile.FavoritesArePublic,
            profile.WatchHistoryIsPublic,
            profile.IsDiscoverable,
            profile.WatchHistorySharedWithFriends,
            profile.FavoritesSharedWithFriends,
            profile.RatingsSharedWithFriends,
            profile.AvatarKey);
}

/// <summary>Response of <c>GET /api/v1/profile/{accountId}</c>.</summary>
public sealed record PublicUserProfileResponse(
    string? DisplayName,
    string? Biography,
    string? AvatarUrl,
    IReadOnlyList<Guid> FavoriteMovieIds,
    IReadOnlyList<Guid> FavoriteSeriesIds,
    string? AvatarKey)
{
    public static PublicUserProfileResponse From(PublicUserProfileData profile) =>
        new(
            profile.DisplayName,
            profile.Biography,
            profile.AvatarUrl,
            profile.FavoriteMovieIds,
            profile.FavoriteSeriesIds,
            profile.AvatarKey);
}
