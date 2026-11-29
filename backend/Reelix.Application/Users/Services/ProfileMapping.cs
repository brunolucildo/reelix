using Reelix.Domain.Users;

namespace Reelix.Application.Users;

internal static class ProfileMapping
{
    public static UserProfileData ToData(this UserProfile profile) => new(
        profile.DisplayName,
        profile.Biography,
        null,
        profile.ProfileIsPublic,
        profile.FavoritesArePublic,
        profile.WatchHistoryIsPublic,
        profile.IsDiscoverable,
        profile.WatchHistorySharedWithFriends,
        profile.FavoritesSharedWithFriends,
        profile.RatingsSharedWithFriends,
        profile.AvatarKey);
}
