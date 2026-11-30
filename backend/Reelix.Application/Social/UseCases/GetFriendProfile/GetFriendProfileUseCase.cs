using Reelix.Application.Authentication;
using Reelix.Application.Catalog;
using Reelix.Application.Lists;
using Reelix.Application.Moderation;
using Reelix.Application.Users;
using Reelix.Domain.Social;
using Reelix.Domain.Users;

namespace Reelix.Application.Social;

/// <summary>
/// <c>GET /social/friends/{accountId}/profile</c>: a profile visible to the caller
/// (<see cref="ProfileDiscovery.IsVisibleTo"/>). The biography shows only on a public profile;
/// favorites and the sharing flags show only between accepted friends with the owner's consent.
/// A person blocked in either direction is "not found" (spec 0030). It never writes.
/// </summary>
public sealed class GetFriendProfileUseCase(
    IUserAccountRepository accounts,
    IUserProfileDirectory profiles,
    IFriendRelationshipReader relationships,
    ISharedFavoritesReader favorites,
    ICatalogReferenceReader catalog,
    IBlockDirectory blocks)
{
    public const int FavoritesLimit = 100;

    public async Task<GetFriendProfileResult> ExecuteAsync(
        GetFriendProfileQuery query,
        CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        var viewerId = account?.Id ?? Guid.Empty;
        if (account is not null &&
            (await blocks.GetBlockedWithAsync(viewerId, cancellationToken)).Contains(query.FriendAccountId))
        {
            // Blocked in either direction: the same "not found" as a profile that is not visible (spec 0030, R8).
            return new GetFriendProfileResult(null);
        }

        var relationship = account is null
            ? null
            : (await relationships.GetWithAsync(viewerId, [query.FriendAccountId], cancellationToken))
                .GetValueOrDefault(query.FriendAccountId);
        var card = (await profiles.GetCardsAsync([query.FriendAccountId], cancellationToken))
            .GetValueOrDefault(query.FriendAccountId);
        var isActive = relationship?.Status is FriendRelationshipStatus.Accepted or FriendRelationshipStatus.Pending;
        if (card is null ||
            !ProfileDiscovery.IsVisibleTo(card.ProfileIsPublic, card.IsDiscoverable, viewerId == query.FriendAccountId, isActive))
        {
            return new GetFriendProfileResult(null);
        }

        var areFriends = relationship?.Status == FriendRelationshipStatus.Accepted;
        var favoritesShared = areFriends && card.FavoritesShared;
        IReadOnlyList<SharedFavorite> shared = [];
        if (favoritesShared)
        {
            var entries = await favorites.GetFavoritesAsync(query.FriendAccountId, FavoritesLimit, cancellationToken);
            var references = await catalog.GetReferencesAsync(
                entries.Select(entry => entry.TitleId).ToArray(),
                cancellationToken);
            shared = entries
                .Select(entry => new SharedFavorite(
                    entry.TitleId,
                    entry.ContentType.ToLowerInvariant(),
                    references[entry.TitleId].Provider,
                    references[entry.TitleId].ExternalId))
                .ToArray();
        }

        return new GetFriendProfileResult(new FriendProfile(
            card.AccountId,
            DisplayNamePolicy.Shown(card.DisplayName),
            card.ProfileIsPublic ? card.Biography : null,
            shared,
            relationship?.Status.ToApplication(),
            relationship?.RelationshipId,
            relationship?.RequesterAccountId == viewerId,
            viewerId == query.FriendAccountId,
            favoritesShared,
            areFriends && card.WatchHistory.Shared,
            areFriends && card.Ratings.Shared,
            card.AvatarKey));
    }
}
