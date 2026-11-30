namespace Reelix.Application.Authentication;

/// <summary>The caller's account; the e-mail comes from the token and is never stored.</summary>
public sealed record GetAuthenticatedAccountResult(
    Guid Id,
    string? Email,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DeletionScheduledFor);
