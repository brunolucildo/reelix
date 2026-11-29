using Reelix.Application.Authentication;

namespace Reelix.Application.Tracking;

/// <summary>
/// <c>GET /tracking/series/{seriesId}/seasons/{seasonNumber}/episodes/pending</c>: the available
/// episodes of a season that were not watched, in catalog order. It never writes.
/// </summary>
public sealed class GetPendingEpisodesUseCase(
    IUserAccountRepository accounts,
    TrackedContent content,
    ITrackingRecordReader records,
    TimeProvider clock)
{
    public async Task<GetPendingEpisodesResult> ExecuteAsync(
        GetPendingEpisodesQuery query,
        CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        var season = await content.GetSeasonAsync(
            query.SeriesId,
            query.SeasonNumber,
            query.Provider,
            cancellationToken);
        var available = EpisodeAvailability.AvailableEpisodes(season, clock.GetUtcNow());
        var watchedIds = account is null
            ? []
            : await records.GetWatchedEpisodeIdsAsync(
                account.Id,
                query.SeriesId,
                available.Select(episode => episode.Id).ToArray(),
                cancellationToken);

        return new GetPendingEpisodesResult(available
            .Where(episode => !watchedIds.Contains(episode.Id))
            .Select(episode => new PendingEpisode(
                episode.Id,
                episode.EpisodeNumber,
                episode.Title,
                episode.ReleaseDate))
            .ToArray());
    }
}
