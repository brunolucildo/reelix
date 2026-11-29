namespace Reelix.Application.Users;

/// <summary>The new profile; a null consent keeps the saved value, a null avatar keeps the saved avatar.</summary>
public sealed record UpdateOwnProfileCommand(
    Guid SubjectId,
    string? DisplayName,
    string? Biography,
    bool ProfileIsPublic,
    bool FavoritesArePublic,
    bool WatchHistoryIsPublic,
    bool? IsDiscoverable,
    bool? WatchHistorySharedWithFriends,
    bool? FavoritesSharedWithFriends,
    bool? RatingsSharedWithFriends,
    string? AvatarKey);
