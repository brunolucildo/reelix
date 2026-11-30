namespace Reelix.Application.Authentication;

/// <param name="TokenIssuedAt">When the caller's token was issued (<c>iat</c>); null when the token has none.</param>
public sealed record RequestAccountDeletionCommand(Guid SubjectId, DateTimeOffset? TokenIssuedAt);
