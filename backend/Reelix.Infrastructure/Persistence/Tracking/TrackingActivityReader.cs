using Microsoft.EntityFrameworkCore;
using Reelix.Application.Common;
using Reelix.Application.Tracking;
using Reelix.Domain.Tracking;

namespace Reelix.Infrastructure.Persistence.Tracking;

/// <summary>
/// The watch activity Tracking exposes: per-account windows (Social feed) and watched titles and
/// counts (Gamification). Each window is joined in SQL, so a page is cut after the filter.
/// </summary>
public sealed class TrackingActivityReader(ReelixDbContext dbContext)
    : ITrackingActivityReader, IWatchedTitlesReader
{
    public async Task<IReadOnlyList<TrackingActivity>> GetActivitiesAsync(
        IReadOnlyCollection<ActivityWindow> windows,
        TimelinePosition? before,
        int limit,
        CancellationToken cancellationToken)
    {
        if (windows.Count == 0)
        {
            return [];
        }

        var accountIds = windows.Select(window => window.AccountId).ToArray();
        var since = windows.Select(window => window.Since.ToUniversalTime()).ToArray();
        var records = dbContext.TrackingRecords
            .FromSqlInterpolated(
                $"""
                SELECT record.*
                FROM public.tracking_records AS record
                JOIN unnest({accountIds}, {since}) AS shared(account_id, since)
                  ON record.account_id = shared.account_id
                WHERE record.created_at >= shared.since
                """)
            .AsNoTracking();
        if (before is not null)
        {
            records = records.Where(record =>
                record.CreatedAt < before.OccurredAt ||
                (record.CreatedAt == before.OccurredAt && record.Id.CompareTo(before.Id) < 0));
        }

        return await records
            .OrderByDescending(record => record.CreatedAt)
            .ThenByDescending(record => record.Id)
            .Take(limit)
            .Select(record => new TrackingActivity(
                record.Id,
                record.AccountId,
                record.ItemType == TrackingItemType.Movie,
                record.TargetId,
                record.CreatedAt))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WatchedTitle>> GetWatchedAsync(
        Guid accountId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        var records = dbContext.TrackingRecords.AsNoTracking()
            .Where(record => record.AccountId == accountId);
        if (from.HasValue && to.HasValue)
        {
            records = records.Where(record =>
                record.WatchedAt >= from.Value &&
                record.WatchedAt < to.Value);
        }

        return await records
            .Select(record => new WatchedTitle(
                record.TargetId,
                record.ItemType == TrackingItemType.Movie,
                record.SeriesId))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountMoviesWatchedAsync(
        IReadOnlyCollection<Guid> accountIds,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken)
    {
        var ids = accountIds.Distinct().ToArray();
        return await dbContext.TrackingRecords
            .Where(record =>
                ids.Contains(record.AccountId) &&
                record.ItemType == TrackingItemType.Movie &&
                record.WatchedAt >= from &&
                record.WatchedAt < to)
            .GroupBy(record => record.AccountId)
            .Select(group => new { AccountId = group.Key, MoviesWatched = group.Count() })
            .ToDictionaryAsync(item => item.AccountId, item => item.MoviesWatched, cancellationToken);
    }
}
