using Microsoft.EntityFrameworkCore;
using Npgsql;
using Reelix.Application.Tracking;
using Reelix.Domain.Tracking;

namespace Reelix.Infrastructure.Persistence.Tracking;

/// <summary>The <c>tracking_records</c> of an account; catalog data is read by the use cases through the Catalog ports.</summary>
public sealed class TrackingRepository(ReelixDbContext dbContext, TimeProvider clock) :
    ITrackingRecordReader,
    ITrackingRecordWriter,
    IEpisodeTrackingLookup
{
    public Task<bool> IsEpisodeTrackedAsync(
        Guid accountId,
        Guid episodeId,
        CancellationToken cancellationToken) =>
        dbContext.Set<TrackingRecord>().AnyAsync(
            record =>
                record.AccountId == accountId &&
                record.TargetId == episodeId &&
                record.ItemType == TrackingItemType.Episode,
            cancellationToken);

    public Task<TrackingRecord?> GetAsync(
        Guid accountId,
        Guid targetId,
        CancellationToken cancellationToken) =>
        dbContext.Set<TrackingRecord>()
            .SingleOrDefaultAsync(
                record => record.AccountId == accountId && record.TargetId == targetId,
                cancellationToken);

    public async Task<TrackingRecord> AddOrUpdateAsync(
        TrackingRecord record,
        CancellationToken cancellationToken)
    {
        var existing = await GetAsync(record.AccountId, record.TargetId, cancellationToken);
        if (existing is not null)
        {
            existing.CorrectWatchedAt(record.WatchedAt, clock.GetUtcNow());
            await dbContext.SaveChangesAsync(cancellationToken);
            return existing;
        }

        dbContext.Set<TrackingRecord>().Add(record);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return record;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "UX_tracking_records_account_target",
            })
        {
            dbContext.Entry(record).State = EntityState.Detached;
            var concurrent = await GetAsync(record.AccountId, record.TargetId, cancellationToken);
            if (concurrent is null)
            {
                throw;
            }

            if (concurrent.ItemType != record.ItemType || concurrent.SeriesId != record.SeriesId)
            {
                throw new TrackingSeriesMismatchException();
            }

            concurrent.CorrectWatchedAt(record.WatchedAt, clock.GetUtcNow());
            await dbContext.SaveChangesAsync(cancellationToken);
            return concurrent;
        }
    }

    public async Task RemoveAsync(
        TrackingRecord record,
        CancellationToken cancellationToken)
    {
        dbContext.Set<TrackingRecord>().Remove(record);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<TrackingPage<TrackingHistoryEntry>> GetHistoryAsync(
        Guid accountId,
        TrackingItemType? type,
        int page,
        int pageSize,
        TrackingHistoryOrder order,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Set<TrackingRecord>()
            .AsNoTracking()
            .Where(record => record.AccountId == accountId);
        if (type is not null)
        {
            query = query.Where(record => record.ItemType == type);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var ordered = order == TrackingHistoryOrder.OldestFirst
            ? query.OrderBy(record => record.WatchedAt).ThenBy(record => record.Id)
            : query.OrderByDescending(record => record.WatchedAt).ThenByDescending(record => record.Id);
        var records = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        var items = records.Select(TrackingHistoryEntry.From).ToArray();

        return new TrackingPage<TrackingHistoryEntry>(items, page, pageSize, totalCount);
    }

    public async Task<TrackingPage<TrackedSeries>> GetSeriesAsync(
        Guid accountId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var episodes = dbContext.Set<TrackingRecord>()
            .AsNoTracking()
            .Where(record =>
                record.AccountId == accountId &&
                record.ItemType == TrackingItemType.Episode &&
                record.SeriesId != null);
        var totalCount = await episodes
            .Select(record => record.SeriesId!.Value)
            .Distinct()
            .CountAsync(cancellationToken);
        var items = await episodes
            .GroupBy(record => record.SeriesId!.Value)
            .Select(group => new
            {
                SeriesId = group.Key,
                WatchedEpisodeCount = group.Count(),
                LastWatchedAt = group.Max(record => record.WatchedAt),
                LatestEpisodeId = group.OrderByDescending(record => record.WatchedAt)
                    .ThenByDescending(record => record.Id).Select(record => record.TargetId).First(),
            })
            .OrderByDescending(group => group.LastWatchedAt)
            .ThenBy(group => group.SeriesId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(group => new TrackedSeries(group.SeriesId, group.WatchedEpisodeCount,
                null, null, group.LatestEpisodeId, null))
            .ToListAsync(cancellationToken);

        return new TrackingPage<TrackedSeries>(items, page, pageSize, totalCount);
    }

    public Task<int> GetWatchedEpisodeCountAsync(
        Guid accountId,
        Guid seriesId,
        CancellationToken cancellationToken) =>
        dbContext.Set<TrackingRecord>()
            .CountAsync(
                record =>
                    record.AccountId == accountId &&
                    record.ItemType == TrackingItemType.Episode &&
                    record.SeriesId == seriesId,
                cancellationToken);

    public async Task<HashSet<Guid>> GetWatchedEpisodeIdsAsync(
        Guid accountId,
        Guid seriesId,
        IReadOnlyCollection<Guid> episodeIds,
        CancellationToken cancellationToken)
    {
        if (episodeIds.Count == 0)
        {
            return [];
        }

        var ids = await dbContext.Set<TrackingRecord>()
            .Where(record =>
                record.AccountId == accountId &&
                record.ItemType == TrackingItemType.Episode &&
                record.SeriesId == seriesId &&
                episodeIds.Contains(record.TargetId))
            .Select(record => record.TargetId)
            .ToListAsync(cancellationToken);
        return ids.ToHashSet();
    }
}
