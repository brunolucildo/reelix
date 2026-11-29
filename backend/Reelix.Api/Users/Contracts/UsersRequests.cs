using Reelix.Application.Users;

namespace Reelix.Api.Users.Contracts;

/// <summary>Body of <c>PUT /api/v1/onboarding/progress</c>; <c>currentStep</c> accepts the name in any case or its number.</summary>
public sealed record SaveOnboardingProgressRequest(
    OnboardingStep CurrentStep,
    IReadOnlyList<int> MovieGenreIds,
    IReadOnlyList<int> SeriesGenreIds,
    IReadOnlyList<Guid> FavoriteMovieIds,
    IReadOnlyList<Guid> FavoriteSeriesIds);

/// <summary>Body of <c>PUT /api/v1/profile</c>; an omitted consent or avatar keeps the saved value.</summary>
public sealed record UpdateProfileRequest(
    string? DisplayName,
    string? Biography,
    bool ProfileIsPublic,
    bool FavoritesArePublic,
    bool WatchHistoryIsPublic,
    bool? IsDiscoverable = null,
    bool? WatchHistorySharedWithFriends = null,
    bool? FavoritesSharedWithFriends = null,
    bool? RatingsSharedWithFriends = null,
    string? AvatarKey = null);
