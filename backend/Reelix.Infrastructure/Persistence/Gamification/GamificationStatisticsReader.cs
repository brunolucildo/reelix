using Microsoft.EntityFrameworkCore;
using Reelix.Application.Catalog;
using Reelix.Application.Gamification;
using Reelix.Application.Tracking;

namespace Reelix.Infrastructure.Persistence.Gamification;

/// <summary>
/// The watching statistics, composed from the ports of the owners: what was watched (Tracking) and
/// the genres and runtime of those titles (Catalog). A period is read in one repeatable-read
/// snapshot; both ports share this scope's context, so they read inside the same transaction.
/// </summary>
public sealed class GamificationStatisticsReader(
    ReelixDbContext dbContext,
    IWatchedTitlesReader watched,
    ICatalogTitleFacts catalog,
    TimeProvider clock)
    : IGamificationStatisticsReader
{
    private const int MaxRuntimeMinutes = 1440;

    public Task<GamificationStatistics> GetLifetimeAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        ReadAsync(accountId, null, null, cancellationToken);

    public async Task<GamificationStatistics> GetPeriodAsync(
        Guid accountId,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.RepeatableRead,
            cancellationToken);
        var statistics = await ReadAsync(accountId, periodStart, periodEnd, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return statistics;
    }

    private async Task<GamificationStatistics> ReadAsync(
        Guid accountId,
        DateTimeOffset? periodStart,
        DateTimeOffset? periodEnd,
        CancellationToken cancellationToken)
    {
        var titles = await watched.GetWatchedAsync(accountId, periodStart, periodEnd, cancellationToken);
        var facts = await catalog.GetFactsAsync(titles.Select(title => title.TargetId).ToArray(), cancellationToken);
        var movies = titles.Where(title => title.IsMovie).ToArray();
        var moviesWatched = movies.Length;
        var episodesWatched = titles.Count - moviesWatched;
        var seriesExplored = titles
            .Where(title => !title.IsMovie && title.SeriesId != null)
            .Select(title => title.SeriesId)
            .Distinct()
            .Count();
        var genresExplored = movies
            .Where(title => facts.ContainsKey(title.TargetId))
            .SelectMany(title => facts[title.TargetId].GenreIds.Select(genre => (facts[title.TargetId].Provider, genre)))
            .Distinct()
            .Count();
        var moviesMissingGenreMetadata = movies.Count(title =>
            !facts.TryGetValue(title.TargetId, out var fact) || fact.GenreIds.Count == 0);
        var knownRuntime = titles
            .Select(title => facts.GetValueOrDefault(title.TargetId))
            .Where(fact => fact?.RuntimeMinutes is > 0 and <= MaxRuntimeMinutes)
            .Select(fact => fact!)
            .ToArray();
        var itemsWithRuntime = knownRuntime.Length;
        int? estimatedMinutes = itemsWithRuntime == 0 ? null : knownRuntime.Sum(fact => fact.RuntimeMinutes!.Value);
        int? metadataVersion = itemsWithRuntime == 0 ? null : knownRuntime.Max(fact => fact.MetadataVersion);
        var metadataUpdatedAt = itemsWithRuntime == 0 ? null : knownRuntime.Max(fact => fact.MetadataUpdatedAt);
        var sources = knownRuntime
            .Select(fact => fact.Provider)
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToArray();

        return new GamificationStatistics(
            periodStart ?? DateTimeOffset.MinValue,
            periodEnd ?? DateTimeOffset.MaxValue,
            moviesWatched,
            episodesWatched,
            seriesExplored,
            genresExplored,
            moviesMissingGenreMetadata,
            itemsWithRuntime,
            moviesWatched + episodesWatched - itemsWithRuntime,
            estimatedMinutes,
            estimatedMinutes.HasValue ? estimatedMinutes.Value / 60m : null,
            sources,
            metadataVersion,
            metadataUpdatedAt,
            null,
            clock.GetUtcNow());
    }
}
