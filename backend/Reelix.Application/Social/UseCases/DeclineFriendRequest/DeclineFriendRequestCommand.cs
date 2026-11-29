namespace Reelix.Application.Social;

public sealed record DeclineFriendRequestCommand(Guid SubjectId, Guid RelationshipId);
