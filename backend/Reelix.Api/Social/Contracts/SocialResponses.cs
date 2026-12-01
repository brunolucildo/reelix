using Reelix.Application.Social;

namespace Reelix.Api.Social.Contracts;

/// <summary>Response of the friend request writes: the relationship and its new status.</summary>
public sealed record SocialActionResult(Guid RelationshipId, FriendshipStatus Status)
{
    public static SocialActionResult From(FriendshipAction action) => new(action.RelationshipId, action.Status);
}

public sealed record SocialUserResponse(
    Guid AccountId,
    string DisplayName,
    FriendshipStatus? RelationshipStatus,
    Guid? RelationshipId,
    bool RequestSentByMe,
    string? AvatarKey)
{
    public static SocialUserResponse From(SocialUser user) =>
        new(user.AccountId, user.DisplayName, user.RelationshipStatus, user.RelationshipId, user.RequestSentByMe, user.AvatarKey);
}

public sealed record FriendRequestResponse(
    Guid RelationshipId,
    Guid AccountId,
    string DisplayName,
    DateTimeOffset CreatedAt,
    string? AvatarKey)
{
    public static FriendRequestResponse From(FriendRequest request) =>
        new(request.RelationshipId, request.AccountId, request.DisplayName, request.CreatedAt, request.AvatarKey);
}

public sealed record FriendItemResponse(
    Guid RelationshipId,
    Guid AccountId,
    string DisplayName,
    DateTimeOffset Since,
    string? AvatarKey)
{
    public static FriendItemResponse From(FriendItem friend) =>
        new(friend.RelationshipId, friend.AccountId, friend.DisplayName, friend.Since, friend.AvatarKey);
}

/// <summary>A page of a social list with the cursor of the next page, when there is one.</summary>
public sealed record SocialPageResponse<T>(IReadOnlyList<T> Items, string? NextCursor);

public sealed record SocialActivityResponse(
    Guid Id,
    Guid ActorAccountId,
    string ActorDisplayName,
    string ActivityType,
    Guid TargetId,
    string TargetType,
    string Provider,
    string ExternalId,
    DateTimeOffset OccurredAt,
    string? ActorAvatarKey)
{
    public static SocialActivityResponse From(SocialActivity activity) =>
        new(
            activity.Id,
            activity.ActorAccountId,
            activity.ActorDisplayName,
            activity.ActivityType,
            activity.TargetId,
            activity.TargetType,
            activity.Provider,
            activity.ExternalId,
            activity.OccurredAt,
            activity.ActorAvatarKey);
}

/// <summary>Response of the feed and of a friend's activities.</summary>
public sealed record SocialActivityPageResponse(IReadOnlyList<SocialActivityResponse> Items, string? NextCursor)
{
    public static SocialActivityPageResponse From(SocialActivityPage page) =>
        new(page.Items.Select(SocialActivityResponse.From).ToArray(), page.NextCursor);
}

public sealed record SharedFavoriteResponse(Guid TitleId, string ContentType, string Provider, string ExternalId);

/// <summary>Response of <c>GET /api/v1/social/friends/{accountId}/profile</c>.</summary>
public sealed record FriendProfileResponse(
    Guid AccountId,
    string DisplayName,
    string? Biography,
    IReadOnlyList<SharedFavoriteResponse> Favorites,
    FriendshipStatus? RelationshipStatus,
    Guid? RelationshipId,
    bool RequestSentByMe,
    bool IsSelf,
    bool FavoritesShared,
    bool WatchHistoryShared,
    bool RatingsShared,
    string? AvatarKey)
{
    public static FriendProfileResponse From(FriendProfile profile) =>
        new(
            profile.AccountId,
            profile.DisplayName,
            profile.Biography,
            profile.Favorites
                .Select(favorite => new SharedFavoriteResponse(
                    favorite.TitleId,
                    favorite.ContentType,
                    favorite.Provider,
                    favorite.ExternalId))
                .ToArray(),
            profile.RelationshipStatus,
            profile.RelationshipId,
            profile.RequestSentByMe,
            profile.IsSelf,
            profile.FavoritesShared,
            profile.WatchHistoryShared,
            profile.RatingsShared,
            profile.AvatarKey);
}
