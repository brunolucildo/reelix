using Microsoft.EntityFrameworkCore;
using Reelix.Application.Users;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Users;

/// <summary>Reads profile cards for the other modules; it decides nothing about what they show.</summary>
public sealed class UserProfileDirectory(ReelixDbContext dbContext) : IUserProfileDirectory
{
    public async Task<IReadOnlyDictionary<Guid, ProfileCard>> GetCardsAsync(
        IReadOnlyCollection<Guid> accountIds,
        CancellationToken cancellationToken)
    {
        var ids = accountIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return new Dictionary<Guid, ProfileCard>();
        }

        var profiles = await dbContext.UserProfiles.AsNoTracking()
            .Where(profile => ids.Contains(profile.AccountId))
            .ToArrayAsync(cancellationToken);
        return profiles.ToDictionary(profile => profile.AccountId, ToCard);
    }

    public async Task<IReadOnlyList<ProfileCard>> SearchDiscoverableAsync(
        Guid excludedAccountId,
        string namePrefix,
        int limit,
        CancellationToken cancellationToken)
    {
        var escapedPrefix = namePrefix.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        var profiles = await dbContext.UserProfiles
            .AsNoTracking()
            .Where(profile => profile.AccountId != excludedAccountId)
            .Where(ProfileDiscovery.IsDiscoverable)
            .Where(profile =>
                profile.DisplayName != null &&
                EF.Functions.ILike(profile.DisplayName, $"{escapedPrefix}%", "\\"))
            .OrderBy(profile => profile.DisplayName)
            .ThenBy(profile => profile.AccountId)
            .Take(limit)
            .ToArrayAsync(cancellationToken);
        return profiles.Select(ToCard).ToArray();
    }

    private static ProfileCard ToCard(UserProfile profile) => new(
        profile.AccountId,
        profile.DisplayName,
        profile.Biography,
        profile.AvatarKey,
        profile.ProfileIsPublic,
        profile.IsDiscoverable,
        new SharingWindow(profile.WatchHistorySharedWithFriends, profile.WatchHistorySharedWithFriendsSince),
        profile.FavoritesSharedWithFriends,
        new SharingWindow(profile.RatingsSharedWithFriends, profile.RatingsSharedWithFriendsSince));
}
