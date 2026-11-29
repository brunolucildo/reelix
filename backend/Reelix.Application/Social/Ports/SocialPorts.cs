using Reelix.Domain.Social;

namespace Reelix.Application.Social;

/// <summary>A relationship as seen from one account: the other account and who asked.</summary>
public sealed record RelationshipView(
    Guid RelationshipId,
    Guid OtherAccountId,
    FriendRelationshipStatus Status,
    Guid RequesterAccountId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Writes of relationships; the social event, when there is one, is saved in the same transaction (ADR 0007).</summary>
public interface IFriendRelationshipStore
{
    /// <summary>The relationship, tracked for a change; null when it does not exist.</summary>
    Task<FriendRelationship?> FindAsync(Guid relationshipId, CancellationToken cancellationToken);

    /// <summary>The relationship of the pair (either order), tracked for a change; null when they never related.</summary>
    Task<FriendRelationship?> FindBetweenAsync(Guid firstAccountId, Guid secondAccountId, CancellationToken cancellationToken);

    /// <summary>
    /// Saves a new or restarted request with its event. A concurrent request of the same pair breaks
    /// the unique index and is reported as <see cref="FriendshipConflictException"/>.
    /// </summary>
    Task SaveRequestAsync(
        FriendRelationship relationship,
        bool isNew,
        SocialEvent requested,
        CancellationToken cancellationToken);

    /// <summary>
    /// Saves an answer, cancellation or removal, with its event when one is given. A concurrent
    /// change of the same row is reported as <see cref="FriendshipConflictException"/>.
    /// </summary>
    Task SaveTransitionAsync(
        FriendRelationship relationship,
        SocialEvent? socialEvent,
        CancellationToken cancellationToken);
}

/// <summary>Reads of relationships; it decides nothing about what the caller may see.</summary>
public interface IFriendRelationshipReader
{
    /// <summary>The caller's relationships with the given accounts, keyed by the other account.</summary>
    Task<IReadOnlyDictionary<Guid, RelationshipView>> GetWithAsync(
        Guid accountId,
        IReadOnlyCollection<Guid> otherAccountIds,
        CancellationToken cancellationToken);

    /// <summary>Accepted friendships, most recently changed first (then by id), after the cursor.</summary>
    Task<IReadOnlyList<RelationshipView>> GetFriendsPageAsync(
        Guid accountId,
        SocialCursor? cursor,
        int limit,
        CancellationToken cancellationToken);

    /// <summary>Pending requests received or sent, newest first (then by id), after the cursor.</summary>
    Task<IReadOnlyList<RelationshipView>> GetRequestsPageAsync(
        Guid accountId,
        bool incoming,
        SocialCursor? cursor,
        int limit,
        CancellationToken cancellationToken);
}
