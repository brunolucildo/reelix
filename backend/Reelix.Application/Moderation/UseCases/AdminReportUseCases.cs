using Reelix.Application.Common;
using Reelix.Application.Errors;
using Reelix.Domain.Moderation;

namespace Reelix.Application.Moderation;

/// <summary><c>GET /admin/reports</c>: the reports by state, oldest first, for the owner (spec 0030, R11).</summary>
public sealed class ListReportsUseCase(IReportRepository reports)
{
    public async Task<ReportsListing> ExecuteAsync(ListReportsQuery query, CancellationToken cancellationToken)
    {
        PageRequest.Validate(query.Page, query.PageSize, PagePolicy.Moderation);
        ReportStatus? status = query.Status is null
            ? null
            : ModerationVocabulary.Parse<ReportStatus>(query.Status, "Estado");
        var page = await reports.ListAsync(status, query.Page, query.PageSize, cancellationToken);
        return new ReportsListing(
            page.Items.Select(ModerationVocabulary.Summarize).ToArray(),
            query.Page,
            query.PageSize,
            page.TotalCount);
    }
}

/// <summary>
/// <c>GET /admin/reports/{id}</c>: a report with the content as it was reported (the saved copy) and as
/// it is now, so the owner sees an edit made after the report (spec 0030, R20).
/// </summary>
public sealed class GetReportUseCase(
    IReportRepository reports,
    IEnumerable<IReportedContentModerator> moderators)
{
    public async Task<ReportDetail?> ExecuteAsync(GetReportQuery query, CancellationToken cancellationToken)
    {
        var report = await reports.GetAsync(query.ReportId, cancellationToken);
        if (report is null)
        {
            return null;
        }

        var moderator = moderators.FirstOrDefault(candidate => candidate.TargetType == report.TargetType);
        var current = moderator is null ? null : await moderator.DescribeCurrentAsync(report.TargetId, cancellationToken);
        return new ReportDetail(ModerationVocabulary.Summarize(report), report.Snapshot, current);
    }
}

/// <summary>
/// <c>POST /admin/reports/{id}/resolve</c>: the owner hides the reported content or dismisses the
/// report (spec 0030, R12). Both are idempotent: a closed report stays as it is. Hiding content that no
/// longer exists is a conflict; the owner dismisses that report instead.
/// </summary>
public sealed class ResolveReportUseCase(
    IReportRepository reports,
    IEnumerable<IReportedContentModerator> moderators,
    TimeProvider clock)
{
    public async Task<ReportDetail?> ExecuteAsync(ResolveReportCommand command, CancellationToken cancellationToken)
    {
        var action = ModerationVocabulary.Parse<ModerationAction>(command.Action, "Ação");
        var report = await reports.GetAsync(command.ReportId, cancellationToken);
        if (report is null)
        {
            return null;
        }

        if (report.Status == ReportStatus.Open)
        {
            if (action == ModerationAction.Hide)
            {
                var moderator = moderators.FirstOrDefault(candidate => candidate.TargetType == report.TargetType)
                    ?? throw new ConflictError("Este tipo de conteúdo não pode ser ocultado.");
                if (!await moderator.HideAsync(report.TargetId, cancellationToken))
                {
                    throw new ConflictError("O conteúdo não existe mais. Descarte a denúncia.");
                }
            }

            report.Close(
                action == ModerationAction.Hide ? ReportStatus.Resolved : ReportStatus.Dismissed,
                clock.GetUtcNow());
            await reports.SaveAsync(report, cancellationToken);
        }

        return new ReportDetail(ModerationVocabulary.Summarize(report), report.Snapshot, null);
    }
}

/// <summary>The retention job: erases the closed reports older than 12 months (spec 0030, R15).</summary>
public sealed class PurgeExpiredReportsUseCase(IReportRepository reports, TimeProvider clock)
{
    public Task<int> ExecuteAsync(CancellationToken cancellationToken) =>
        reports.DeleteExpiredAsync(clock.GetUtcNow(), cancellationToken);
}
