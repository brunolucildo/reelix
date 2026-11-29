namespace Reelix.Application.Social;

public sealed record AcceptFriendRequestCommand(Guid SubjectId, Guid RelationshipId);
