namespace Reelix.Application.Social;

public sealed record SendFriendRequestCommand(Guid SubjectId, Guid TargetAccountId);
