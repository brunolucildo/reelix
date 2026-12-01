using Reelix.Domain.Moderation;

namespace Reelix.Application.Moderation;

/// <param name="TargetType"><c>comment</c>, <c>profile</c> or <c>rating</c>.</param>
/// <param name="Reason"><c>spam</c>, <c>harassment</c>, <c>inappropriate</c>, <c>spoiler</c> or <c>other</c>.</param>
public sealed record ReportContentCommand(
    Guid SubjectId,
    string TargetType,
    Guid TargetId,
    string Reason,
    string? Details);

/// <param name="ReportId">The report (new or the reporter's open one); null when the target cannot be reported (404).</param>
/// <param name="OwnerAccountId">The author of the content, so the app can offer to block them after the report.</param>
public sealed record ReportContentResult(Guid? ReportId, bool Created, Guid? OwnerAccountId = null);

public sealed record BlockPersonCommand(Guid SubjectId, Guid TargetAccountId);

public sealed record UnblockPersonCommand(Guid SubjectId, Guid TargetAccountId);

public sealed record GetBlockedPeopleQuery(Guid SubjectId, int Page = 1, int PageSize = 20);

public sealed record BlockedPerson(Guid AccountId, string DisplayName, string? AvatarKey, DateTimeOffset BlockedAt);

/// <summary>One page of the people the caller blocked, newest first (spec 0033, R2).</summary>
public sealed record BlockedPeoplePage(IReadOnlyList<BlockedPerson> Items, int Page, int PageSize, int TotalCount);

/// <param name="Status"><c>open</c>, <c>resolved</c> or <c>dismissed</c>; null for every state.</param>
public sealed record ListReportsQuery(string? Status, int Page, int PageSize);

/// <summary>A report as the owner sees it; the reporter is shown to the owner only (spec 0030, R6).</summary>
public sealed record ReportSummary(
    Guid Id,
    Guid? ReporterAccountId,
    string TargetType,
    Guid TargetId,
    Guid TargetOwnerAccountId,
    string Reason,
    string? Details,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ClosedAt);

public sealed record ReportsListing(IReadOnlyList<ReportSummary> Items, int Page, int PageSize, int TotalCount);

public sealed record GetReportQuery(Guid ReportId);

/// <param name="SavedContent">The content as it was when it was reported.</param>
/// <param name="CurrentContent">The content as it is now; null when it no longer exists.</param>
public sealed record ReportDetail(ReportSummary Report, string? SavedContent, string? CurrentContent);

/// <param name="Action"><c>hide</c> or <c>dismiss</c>.</param>
public sealed record ResolveReportCommand(Guid ReportId, string Action);

/// <summary>Reading and writing the enums of the HTTP contract as the lowercase words of the API.</summary>
public static class ModerationVocabulary
{
    public static T Parse<T>(string? value, string what)
        where T : struct, Enum
    {
        if (value is not null && Enum.TryParse<T>(value, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed))
        {
            return parsed;
        }

        throw new ArgumentException($"{what} inválido.");
    }

    public static string Word(Enum value) => value.ToString().ToLowerInvariant();

    public static ReportSummary Summarize(Report report) => new(
        report.Id,
        report.ReporterAccountId,
        Word(report.TargetType),
        report.TargetId,
        report.TargetOwnerAccountId,
        Word(report.Reason),
        report.Details,
        Word(report.Status),
        report.CreatedAt,
        report.ClosedAt);
}

public enum ModerationAction
{
    Hide,
    Dismiss,
}
