namespace Reelix.Application.Authentication;

/// <summary>What one cycle of the purge did; a failure names the account only (never personal data).</summary>
public sealed record PurgeDeletedAccountsResult(int Purged, IReadOnlyList<PurgeFailure> Failures);

public sealed record PurgeFailure(Guid AccountId, Exception Error);
