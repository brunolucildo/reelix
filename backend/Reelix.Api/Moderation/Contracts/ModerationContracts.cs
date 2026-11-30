namespace Reelix.Api.Moderation.Contracts;

/// <param name="TargetType"><c>comment</c>, <c>profile</c> or <c>rating</c>.</param>
/// <param name="TargetId">The comment or rating id, or the profile owner's account id.</param>
/// <param name="Reason"><c>spam</c>, <c>harassment</c>, <c>inappropriate</c>, <c>spoiler</c> or <c>other</c>.</param>
/// <param name="Details">Optional text, up to 300 characters.</param>
public sealed record CreateReportRequest(string TargetType, Guid TargetId, string Reason, string? Details);

/// <param name="OwnerAccountId">The author of the reported content (a public name the reporter already sees), to block them.</param>
public sealed record ReportCreatedResponse(Guid Id, Guid OwnerAccountId);

public sealed record BlockedPersonResponse(Guid AccountId, string DisplayName, string? AvatarKey, DateTimeOffset BlockedAt);

/// <summary>Response of <c>GET /api/v1/blocks</c>: one page of blocked people and the total.</summary>
public sealed record BlockedPeoplePageResponse(
    IReadOnlyList<BlockedPersonResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);

/// <summary>A report as the owner sees it through the administrative API.</summary>
public sealed record AdminReportResponse(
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

public sealed record AdminReportsPageResponse(
    IReadOnlyList<AdminReportResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);

/// <param name="SavedContent">The content as it was when it was reported.</param>
/// <param name="CurrentContent">The content as it is now; null when it no longer exists.</param>
public sealed record AdminReportDetailResponse(AdminReportResponse Report, string? SavedContent, string? CurrentContent);

/// <param name="Action"><c>hide</c> the reported content or <c>dismiss</c> the report.</param>
public sealed record ResolveReportRequest(string Action);
