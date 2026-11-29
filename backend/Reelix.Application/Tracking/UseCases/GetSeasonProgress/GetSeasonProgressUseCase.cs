using Reelix.Application.Authentication;

namespace Reelix.Application.Tracking;

/// <summary><c>GET /tracking/series/{seriesId}/seasons/{seasonNumber}/progress</c>: progress of one season. It never writes.</summary>
public sealed class GetSeasonProgressUseCase(
    IUserAccountRepository accounts,
    TrackedContent content,
    ITrackingRecordReader records,
    TimeProvider clock)
{
    public async Task<GetSeasonProgressResult> ExecuteAsync(
        GetSeasonProgressQuery query,
        CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        var season = await content.GetSeasonAsync(
            query.SeriesId,
            query.SeasonNumber,
            query.Provider,
            cancellationToken);
        var episodeIds = EpisodeAvailability.AvailableEpisodes(season, clock.GetUtcNow())
            .Select(episode => episode.Id)
            .ToArray();
        var watchedCount = account is null
            ? 0
            : (await records.GetWatchedEpisodeIdsAsync(account.Id, query.SeriesId, episodeIds, cancellationToken)).Count;
        var availableCount = episodeIds.Length;

        return new GetSeasonProgressResult(new SeasonProgress(
            query.SeriesId,
            season.Id,
            season.SeasonNumber,
            watchedCount,
            availableCount,
            availableCount - watchedCount,
            EpisodeAvailability.Percentage(watchedCount, availableCount),
            EpisodeAvailability.IsComplete(watchedCount, availableCount)));
    }
}
