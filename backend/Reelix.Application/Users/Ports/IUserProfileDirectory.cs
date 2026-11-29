using Reelix.Domain.Users;

namespace Reelix.Application.Users;

/// <summary>What other modules may read of a profile: name, avatar, visibility and consents.</summary>
public sealed record ProfileCard(
    Guid AccountId,
    string? DisplayName,
    string? Biography,
    string? AvatarKey,
    bool ProfileIsPublic,
    bool IsDiscoverable,
    SharingWindow WatchHistory,
    bool FavoritesShared,
    SharingWindow Ratings);

/// <summary>
/// Port exposed by Users to the other modules: the profile facts they show or decide on. Accounts
/// without a profile are absent from the results.
/// </summary>
public interface IUserProfileDirectory
{
    Task<IReadOnlyDictionary<Guid, ProfileCard>> GetCardsAsync(
        IReadOnlyCollection<Guid> accountIds,
        CancellationToken cancellationToken);

    /// <summary>
    /// Discoverable profiles (<see cref="ProfileDiscovery"/>) other than <paramref name="excludedAccountId"/>
    /// whose display name starts with <paramref name="namePrefix"/> (case-insensitive, wildcards
    /// taken literally), ordered by name and then account id.
    /// </summary>
    Task<IReadOnlyList<ProfileCard>> SearchDiscoverableAsync(
        Guid excludedAccountId,
        string namePrefix,
        int limit,
        CancellationToken cancellationToken);
}
