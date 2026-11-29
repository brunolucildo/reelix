namespace Reelix.Api.Social.Contracts;

/// <summary>Body of <c>POST /api/v1/social/friend-requests</c>.</summary>
public sealed record CreateFriendRequest(Guid AccountId);
