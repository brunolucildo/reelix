using Reelix.Domain.Moderation;

namespace Reelix.Application.Moderation;

/// <summary>A page of reports for the owner (oldest first).</summary>
public sealed record ReportPage(IReadOnlyList<Report> Items, int TotalCount);

public sealed record BlockPage(IReadOnlyList<Block> Items, int TotalCount);

/// <summary>Moderation's reports (spec 0030). Private to the module.</summary>
public interface IReportRepository
{
    /// <summary>The open report of this reporter on this target, or null.</summary>
    Task<Report?> FindOpenAsync(
        Guid reporterAccountId,
        ReportTargetType targetType,
        Guid targetId,
        CancellationToken cancellationToken);

    Task AddAsync(Report report, CancellationToken cancellationToken);

    /// <summary>The report, tracked for a change; null when it does not exist.</summary>
    Task<Report?> GetAsync(Guid reportId, CancellationToken cancellationToken);

    Task<ReportPage> ListAsync(
        ReportStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task SaveAsync(Report report, CancellationToken cancellationToken);

    /// <summary>Erases the closed reports past their retention; returns how many.</summary>
    Task<int> DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken);
}

/// <summary>Moderation's blocks. Private to the module.</summary>
public interface IBlockStore
{
    /// <summary>Saves the block unless the pair already has one in this direction; true when it was added.</summary>
    Task<bool> AddIfMissingAsync(Block block, CancellationToken cancellationToken);

    /// <summary>Removes the block of <paramref name="blockerAccountId"/> on the other account; true when it existed.</summary>
    Task<bool> RemoveAsync(Guid blockerAccountId, Guid blockedAccountId, CancellationToken cancellationToken);

    /// <summary>One page of the blocks of <paramref name="blockerAccountId"/>, newest first, and their total.</summary>
    Task<BlockPage> ListByBlockerAsync(
        Guid blockerAccountId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}

/// <summary>
/// Port Moderation exposes to the other modules: the accounts that block the given account or are
/// blocked by it. A block is mutual in effect, so a module hides everything of these accounts.
/// </summary>
public interface IBlockDirectory
{
    Task<IReadOnlySet<Guid>> GetBlockedWithAsync(Guid accountId, CancellationToken cancellationToken);
}

/// <summary>What a report points at, as the reporter saw it.</summary>
public sealed record ReportableContent(Guid OwnerAccountId, string Snapshot);

/// <summary>
/// Implemented by the module that owns the content: finds a piece of content the reporter can see
/// and does not own, with the text to keep in the report (spec 0030, R1 to R3).
/// </summary>
public interface IReportTargetReader
{
    ReportTargetType TargetType { get; }

    /// <summary>Null when the target does not exist, is not visible to the reporter or is the reporter's own.</summary>
    Task<ReportableContent?> FindVisibleToAsync(
        Guid reporterAccountId,
        Guid targetId,
        CancellationToken cancellationToken);
}

/// <summary>Implemented by the module that owns the content: what the owner's action does to it (spec 0030, R12).</summary>
public interface IReportedContentModerator
{
    ReportTargetType TargetType { get; }

    /// <summary>The content as it is now, for the owner to compare; null when it no longer exists.</summary>
    Task<string?> DescribeCurrentAsync(Guid targetId, CancellationToken cancellationToken);

    /// <summary>Hides the content from other people; false when it no longer exists. Idempotent.</summary>
    Task<bool> HideAsync(Guid targetId, CancellationToken cancellationToken);
}
