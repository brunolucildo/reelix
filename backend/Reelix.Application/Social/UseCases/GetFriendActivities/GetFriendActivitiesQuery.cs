namespace Reelix.Application.Social;

public sealed record GetFriendActivitiesQuery(Guid SubjectId, Guid FriendAccountId, string? Cursor);
