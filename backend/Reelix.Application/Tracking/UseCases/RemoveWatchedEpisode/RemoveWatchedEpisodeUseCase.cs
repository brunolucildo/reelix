using Reelix.Application.Authentication;
using Reelix.Domain.Tracking;

namespace Reelix.Application.Tracking;

/// <summary>
/// <c>DELETE /tracking/series/{seriesId}/episodes/{episodeId}</c>: removes the episode only when it
/// is tracked under that series (idempotent).
/// </summary>
public sealed class RemoveWatchedEpisodeUseCase(
    IUserAccountRepository accounts,
    ITrackingRecordReader reader,
    ITrackingRecordWriter writer)
{
    public async Task<RemoveWatchedEpisodeResult> ExecuteAsync(
        RemoveWatchedEpisodeCommand command,
        CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        var record = await reader.GetAsync(account.Id, command.EpisodeId, cancellationToken);
        if (record is null ||
            record.ItemType != TrackingItemType.Episode ||
            record.SeriesId != command.SeriesId)
        {
            return new RemoveWatchedEpisodeResult(false);
        }

        await writer.RemoveAsync(record, cancellationToken);
        return new RemoveWatchedEpisodeResult(true);
    }
}
