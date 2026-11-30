using Reelix.Api.Moderation.Contracts;
using Reelix.Application.Moderation;

namespace Reelix.Api.Moderation;

internal static class ModerationMapping
{
    public static AdminReportResponse ToResponse(this ReportSummary report) => new(
        report.Id,
        report.ReporterAccountId,
        report.TargetType,
        report.TargetId,
        report.TargetOwnerAccountId,
        report.Reason,
        report.Details,
        report.Status,
        report.CreatedAt,
        report.ClosedAt);

    public static AdminReportDetailResponse ToResponse(this ReportDetail detail) =>
        new(detail.Report.ToResponse(), detail.SavedContent, detail.CurrentContent);
}
