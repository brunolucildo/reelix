namespace Reelix.Application.Authentication;

public sealed record GetAuthenticatedAccountQuery(Guid SubjectId, string? Email);
