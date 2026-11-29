namespace Reelix.Application.Social;

/// <summary>The profile, or null when the caller may not see it (404, never 403).</summary>
public sealed record GetFriendProfileResult(FriendProfile? Profile);
