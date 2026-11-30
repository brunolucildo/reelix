namespace Reelix.Application.Social;

/// <summary>State of a relationship between two accounts. Mirrors the Domain enum with the same names and values (same JSON).</summary>
public enum FriendshipStatus
{
    Pending,
    Accepted,
    Declined,
    Cancelled,
    Removed,
}

/// <summary>A search result: a discoverable profile and the caller's relationship with it, if any.</summary>
public sealed record SocialUser(
    Guid AccountId,
    string DisplayName,
    FriendshipStatus? RelationshipStatus,
    Guid? RelationshipId,
    bool RequestSentByMe,
    string? AvatarKey);

public sealed record FriendRequest(
    Guid RelationshipId,
    Guid AccountId,
    string DisplayName,
    DateTimeOffset CreatedAt,
    string? AvatarKey);

public sealed record FriendItem(
    Guid RelationshipId,
    Guid AccountId,
    string DisplayName,
    DateTimeOffset Since,
    string? AvatarKey);

/// <summary>A friend's activity in the feed: a watched movie or episode, or an updated public rating.</summary>
public sealed record SocialActivity(
    Guid Id,
    Guid ActorAccountId,
    string ActorDisplayName,
    string ActivityType,
    Guid TargetId,
    string TargetType,
    string Provider,
    string ExternalId,
    DateTimeOffset OccurredAt,
    string? ActorAvatarKey);

public sealed record SocialActivityPage(
    IReadOnlyList<SocialActivity> Items,
    string? NextCursor);

public sealed record SocialPage<T>(
    IReadOnlyList<T> Items,
    string? NextCursor);

public sealed record SharedFavorite(
    Guid TitleId,
    string ContentType,
    string Provider,
    string ExternalId);

/// <summary>What the caller may see of another account's profile, by relationship and consent.</summary>
public sealed record FriendProfile(
    Guid AccountId,
    string DisplayName,
    string? Biography,
    IReadOnlyList<SharedFavorite> Favorites,
    FriendshipStatus? RelationshipStatus,
    Guid? RelationshipId,
    bool RequestSentByMe,
    bool IsSelf,
    bool FavoritesShared,
    bool WatchHistoryShared,
    bool RatingsShared,
    string? AvatarKey);

/// <summary>The relationship after a request, an answer, a cancellation or a removal.</summary>
public sealed record FriendshipAction(Guid RelationshipId, FriendshipStatus Status);

/// <summary>
/// The paging cursor of the social lists, serialized as JSON (<c>OccurredAt</c>, <c>Id</c>) and
/// encoded as base64url; the names are part of the cursor format and never change.
/// </summary>
public sealed record SocialCursor(DateTimeOffset OccurredAt, Guid Id);
