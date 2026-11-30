using Microsoft.EntityFrameworkCore;
using Reelix.Application.Moderation;
using Reelix.Domain.Moderation;

namespace Reelix.Infrastructure.Persistence.Moderation;

/// <summary>Reports of the Moderation module (spec 0030).</summary>
public sealed class ReportRepository(ReelixDbContext dbContext) : IReportRepository
{
    public Task<Report?> FindOpenAsync(
        Guid reporterAccountId,
        ReportTargetType targetType,
        Guid targetId,
        CancellationToken cancellationToken) =>
        dbContext.Reports.SingleOrDefaultAsync(
            report => report.ReporterAccountId == reporterAccountId &&
                      report.TargetType == targetType &&
                      report.TargetId == targetId &&
                      report.Status == ReportStatus.Open,
            cancellationToken);

    public async Task AddAsync(Report report, CancellationToken cancellationToken)
    {
        dbContext.Reports.Add(report);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<Report?> GetAsync(Guid reportId, CancellationToken cancellationToken) =>
        dbContext.Reports.SingleOrDefaultAsync(report => report.Id == reportId, cancellationToken);

    public async Task<ReportPage> ListAsync(
        ReportStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Reports.AsNoTracking()
            .Where(report => status == null || report.Status == status);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(report => report.CreatedAt).ThenBy(report => report.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(cancellationToken);
        return new ReportPage(items, total);
    }

    public Task SaveAsync(Report report, CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public Task<int> DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var limit = now - ReportPolicy.ClosedRetention;
        return dbContext.Reports
            .Where(report => report.Status != ReportStatus.Open && report.ClosedAt != null && report.ClosedAt <= limit)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
