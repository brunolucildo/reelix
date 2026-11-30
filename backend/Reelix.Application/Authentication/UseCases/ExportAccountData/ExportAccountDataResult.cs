namespace Reelix.Application.Authentication;

/// <summary>Everything Reelix keeps about the caller: the account and one section per module.</summary>
public sealed record ExportAccountDataResult(
    DateTimeOffset ExportedAt,
    ExportedAccount Account,
    IReadOnlyDictionary<string, object> Sections);

/// <summary>The account itself; the e-mail comes from the token and is never stored.</summary>
public sealed record ExportedAccount(Guid Id, string? Email, DateTimeOffset CreatedAt, DateTimeOffset? DeletionScheduledFor);
