namespace Reelix.Application.Social;

public sealed record GetFriendsQuery(Guid SubjectId, string? Cursor);
