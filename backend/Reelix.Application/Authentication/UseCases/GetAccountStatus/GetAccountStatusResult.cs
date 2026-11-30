namespace Reelix.Application.Authentication;

public sealed record GetAccountStatusResult(bool IsDeactivated, DateTimeOffset? DeletionScheduledFor);
