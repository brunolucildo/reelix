namespace Reelix.Application.Social;

/// <summary>The pending request, or null when the target profile cannot be discovered (404).</summary>
public sealed record SendFriendRequestResult(FriendshipAction? Request);
