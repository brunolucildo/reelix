namespace Reelix.ArchitectureTests;

/// <summary>A known violation tolerated for now, with the spec that removes it (spec 0021, R4).</summary>
public sealed record AllowlistEntry(string Rule, string Type, string Detail, string Reason, string RemovedBy)
{
    public bool Matches(Violation violation) =>
        violation.Rule == Rule && violation.Type == Type && violation.Detail == Detail;
}

/// <summary>
/// Temporary exceptions to the architecture rules. Empty since spec 0016 finished the backend
/// refactoring: a new entry needs a reason and the spec that will remove it, and an entry that no
/// longer matches a violation fails <c>Allowlist_HasNoObsoleteEntries</c>.
/// </summary>
public static class Allowlist
{
    public static readonly IReadOnlyList<AllowlistEntry> Entries = [];
}
