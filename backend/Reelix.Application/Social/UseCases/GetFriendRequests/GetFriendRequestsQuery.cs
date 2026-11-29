namespace Reelix.Application.Social;

public sealed record GetFriendRequestsQuery(Guid SubjectId, bool Incoming, string? Cursor);
