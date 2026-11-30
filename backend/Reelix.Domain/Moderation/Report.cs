namespace Reelix.Domain.Moderation;

/// <summary>What a report is about (spec 0030). A profile report targets the profile owner's account id.</summary>
public enum ReportTargetType
{
    Comment,
    Profile,
    Rating,
}

public enum ReportReason
{
    Spam,
    Harassment,
    Inappropriate,
    Spoiler,
    Other,
}

public enum ReportStatus
{
    Open,
    Resolved,
    Dismissed,
}

/// <summary>Limits of a report: the optional text, the saved copy of the content and how long a closed one is kept.</summary>
public static class ReportPolicy
{
    public const int MaxDetailsLength = 300;

    public const int MaxSnapshotLength = 4000;

    /// <summary>Resolved and dismissed reports are erased this long after they were closed (R15).</summary>
    public static readonly TimeSpan ClosedRetention = TimeSpan.FromDays(365);
}

/// <summary>
/// A report of one piece of another person's content (spec 0030). The reporter is never shown to the
/// reported person; the content is copied when the report is made so the owner can review what was
/// reported even if the author edits or deletes it afterwards.
/// </summary>
public sealed class Report
{
    private Report()
    {
    }

    private Report(
        Guid id,
        Guid reporterAccountId,
        ReportTargetType targetType,
        Guid targetId,
        Guid targetOwnerAccountId,
        ReportReason reason,
        string? details,
        string? snapshot,
        DateTimeOffset createdAt)
    {
        Id = id;
        ReporterAccountId = reporterAccountId;
        TargetType = targetType;
        TargetId = targetId;
        TargetOwnerAccountId = targetOwnerAccountId;
        Reason = reason;
        Details = details;
        Snapshot = snapshot;
        Status = ReportStatus.Open;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    /// <summary>The reporting account; null once that account was erased (the report is kept anonymous).</summary>
    public Guid? ReporterAccountId { get; private set; }

    public ReportTargetType TargetType { get; private set; }

    public Guid TargetId { get; private set; }

    /// <summary>The author of the content or the profile owner.</summary>
    public Guid TargetOwnerAccountId { get; private set; }

    public ReportReason Reason { get; private set; }

    public string? Details { get; private set; }

    /// <summary>The reported content as it was when the report was made; null once its author was erased.</summary>
    public string? Snapshot { get; private set; }

    public ReportStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? ClosedAt { get; private set; }

    public static Report Create(
        Guid reporterAccountId,
        ReportTargetType targetType,
        Guid targetId,
        Guid targetOwnerAccountId,
        ReportReason reason,
        string? details,
        string? snapshot,
        DateTimeOffset now)
    {
        if (reporterAccountId == Guid.Empty || targetId == Guid.Empty || targetOwnerAccountId == Guid.Empty)
        {
            throw new ArgumentException("A report needs a reporter, a target and its owner.");
        }

        if (reporterAccountId == targetOwnerAccountId)
        {
            throw new ArgumentException("Nobody reports their own content.");
        }

        if (!Enum.IsDefined(reason) || !Enum.IsDefined(targetType))
        {
            throw new ArgumentException("Unknown report reason or target.");
        }

        var cleanDetails = string.IsNullOrWhiteSpace(details) ? null : details.Trim();
        if (cleanDetails is { Length: > ReportPolicy.MaxDetailsLength })
        {
            throw new ArgumentException(
                $"The details of a report have at most {ReportPolicy.MaxDetailsLength} characters.");
        }

        var cleanSnapshot = snapshot is { Length: > ReportPolicy.MaxSnapshotLength }
            ? snapshot[..ReportPolicy.MaxSnapshotLength]
            : snapshot;
        return new Report(
            Guid.NewGuid(),
            reporterAccountId,
            targetType,
            targetId,
            targetOwnerAccountId,
            reason,
            cleanDetails,
            cleanSnapshot,
            now);
    }

    /// <summary>Closes an open report; returns false when it was already closed (the call is idempotent).</summary>
    public bool Close(ReportStatus status, DateTimeOffset now)
    {
        if (status == ReportStatus.Open)
        {
            throw new ArgumentException("A report is closed as resolved or dismissed.");
        }

        if (Status != ReportStatus.Open)
        {
            return false;
        }

        Status = status;
        ClosedAt = now;
        return true;
    }

    /// <summary>Whether the closed report is past its retention and can be erased.</summary>
    public bool IsExpired(DateTimeOffset now) =>
        ClosedAt is { } closedAt && now - closedAt >= ReportPolicy.ClosedRetention;
}
