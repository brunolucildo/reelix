namespace Reelix.Application.Social;

/// <summary>The answered relationship, or null when it does not exist or does not involve the caller (404).</summary>
public sealed record DeclineFriendRequestResult(FriendshipAction? Relationship);
