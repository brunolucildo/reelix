namespace Reelix.Application.Social;

public sealed record CancelFriendRequestCommand(Guid SubjectId, Guid RelationshipId);
