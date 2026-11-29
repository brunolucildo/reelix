using Reelix.Application.Authentication;
using Reelix.Application.Catalog;
using Reelix.Domain.Tracking;

namespace Reelix.Application.Tracking;

/// <summary>
/// <c>PUT /tracking/series/{seriesId}/episodes/{episodeId}</c>: series and episode must exist in
/// the catalog; an episode already tracked under another series is a conflict.
/// </summary>
public sealed class MarkEpisodeWatchedUseCase(
    IUserAccountRepository accounts,
    TrackedContent content,
    ITrackingRecordReader reader,
    ITrackingRecordWriter writer,
    TimeProvider clock)
{
    public async Task<MarkEpisodeWatchedResult> ExecuteAsync(
        MarkEpisodeWatchedCommand command,
        CancellationToken cancellationToken)
    {
        await content.RequireAsync(command.SeriesId, CatalogReferenceType.Series, cancellationToken);
        await content.RequireAsync(command.EpisodeId, CatalogReferenceType.Episode, cancellationToken);
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);

        var existing = await reader.GetAsync(account.Id, command.EpisodeId, cancellationToken);
        if (existing is { ItemType: TrackingItemType.Episode } && existing.SeriesId != command.SeriesId)
        {
            throw new TrackingSeriesMismatchException();
        }

        var record = TrackingRecord.CreateEpisode(
            account.Id,
            command.SeriesId,
            command.EpisodeId,
            clock.GetUtcNow(),
            command.WatchedAt);
        var saved = await writer.AddOrUpdateAsync(record, cancellationToken);
        return new MarkEpisodeWatchedResult(TrackingHistoryEntry.From(saved));
    }
}
