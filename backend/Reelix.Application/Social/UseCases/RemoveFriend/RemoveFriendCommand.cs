namespace Reelix.Application.Social;

public sealed record RemoveFriendCommand(Guid SubjectId, Guid RelationshipId);
