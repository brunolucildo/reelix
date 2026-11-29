using Reelix.Application.Authentication;
using Reelix.Application.Catalog;

namespace Reelix.Application.Tracking;

/// <summary>
/// <c>GET /tracking/series/{seriesId}/progress</c>: progress over every released season, specials
/// included, read season by season in order. Without an inventory (no seasons for the provider) the
/// totals are null. It never writes the account: a subject without one has watched nothing.
/// </summary>
public sealed class GetSeriesProgressUseCase(
    IUserAccountRepository accounts,
    TrackedContent content,
    ITrackingRecordReader records,
    TimeProvider clock)
{
    public async Task<GetSeriesProgressResult> ExecuteAsync(
        GetSeriesProgressQuery query,
        CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        await content.RequireAsync(query.SeriesId, CatalogReferenceType.Series, cancellationToken);
        var seasons = await content.GetSeasonsAsync(query.SeriesId, query.Provider, cancellationToken);
        if (seasons is null)
        {
            var trackedCount = account is null
                ? 0
                : await records.GetWatchedEpisodeCountAsync(account.Id, query.SeriesId, cancellationToken);
            return new GetSeriesProgressResult(new SeriesProgress(query.SeriesId, trackedCount, null, null, null));
        }

        var now = clock.GetUtcNow();
        var availableIds = new HashSet<Guid>();
        foreach (var summary in EpisodeAvailability.ReleasedSeasons(seasons, now))
        {
            var season = await content.GetSeasonAsync(
                query.SeriesId,
                summary.SeasonNumber,
                query.Provider,
                cancellationToken);
            availableIds.UnionWith(EpisodeAvailability.AvailableEpisodes(season, now).Select(episode => episode.Id));
        }

        var watchedCount = account is null
            ? 0
            : (await records.GetWatchedEpisodeIdsAsync(account.Id, query.SeriesId, availableIds, cancellationToken)).Count;
        var availableCount = availableIds.Count;
        return new GetSeriesProgressResult(new SeriesProgress(
            query.SeriesId,
            watchedCount,
            availableCount,
            EpisodeAvailability.Percentage(watchedCount, availableCount),
            EpisodeAvailability.IsComplete(watchedCount, availableCount),
            availableCount - watchedCount));
    }
}
