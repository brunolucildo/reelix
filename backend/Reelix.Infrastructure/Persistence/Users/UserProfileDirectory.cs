using Microsoft.EntityFrameworkCore;
using Reelix.Application.Authentication;
using Reelix.Application.Users;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Users;

/// <summary>
/// Reads profile cards for the other modules; it decides nothing about what they show, except that
/// deactivated accounts (deletion scheduled or purged) have no card (spec 0027, R5).
/// </summary>
public sealed class UserProfileDirectory(ReelixDbContext dbContext, IInactiveAccountDirectory inactiveAccounts)
    : IUserProfileDirectory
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
        var inactive = await inactiveAccounts.GetInactiveAsync(ids, cancellationToken);
        return profiles
            .Where(profile => !inactive.Contains(profile.AccountId))
            .ToDictionary(profile => profile.AccountId, ToCard);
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
        var inactive = await inactiveAccounts.GetInactiveAsync(
            profiles.Select(profile => profile.AccountId).ToArray(),
            cancellationToken);
        return profiles.Where(profile => !inactive.Contains(profile.AccountId)).Select(ToCard).ToArray();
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
