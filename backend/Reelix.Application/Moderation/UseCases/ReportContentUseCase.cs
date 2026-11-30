using Reelix.Application.Authentication;
using Reelix.Domain.Moderation;

namespace Reelix.Application.Moderation;

/// <summary>
/// <c>POST /reports</c>: the caller reports a piece of another person's content that they can see
/// (spec 0030, R1 to R4). The module that owns the content decides what the caller may see and copies
/// the text; a report of invisible, missing or own content is the same "not found". Reporting again
/// while the caller's report is open returns that report.
/// </summary>
public sealed class ReportContentUseCase(
    IUserAccountRepository accounts,
    IEnumerable<IReportTargetReader> readers,
    IReportRepository reports,
    TimeProvider clock)
{
    public async Task<ReportContentResult> ExecuteAsync(
        ReportContentCommand command,
        CancellationToken cancellationToken)
    {
        var targetType = ModerationVocabulary.Parse<ReportTargetType>(command.TargetType, "Tipo de conteúdo");
        var reason = ModerationVocabulary.Parse<ReportReason>(command.Reason, "Motivo");
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        var reader = readers.FirstOrDefault(candidate => candidate.TargetType == targetType);
        var content = reader is null
            ? null
            : await reader.FindVisibleToAsync(account.Id, command.TargetId, cancellationToken);
        if (content is null || content.OwnerAccountId == account.Id)
        {
            return new ReportContentResult(null, false);
        }

        var open = await reports.FindOpenAsync(account.Id, targetType, command.TargetId, cancellationToken);
        if (open is not null)
        {
            return new ReportContentResult(open.Id, false, open.TargetOwnerAccountId);
        }

        var report = Report.Create(
            account.Id,
            targetType,
            command.TargetId,
            content.OwnerAccountId,
            reason,
            command.Details,
            content.Snapshot,
            clock.GetUtcNow());
        await reports.AddAsync(report, cancellationToken);
        return new ReportContentResult(report.Id, true, report.TargetOwnerAccountId);
    }
}
