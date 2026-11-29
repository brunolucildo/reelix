using Reelix.Application.Authentication;
using Reelix.Domain.Tracking;

namespace Reelix.Application.Tracking;

/// <summary><c>DELETE /tracking/movies/{titleId}</c>: removes the movie from the history (idempotent).</summary>
public sealed class RemoveWatchedMovieUseCase(
    IUserAccountRepository accounts,
    ITrackingRecordReader reader,
    ITrackingRecordWriter writer)
{
    public async Task<RemoveWatchedMovieResult> ExecuteAsync(
        RemoveWatchedMovieCommand command,
        CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        var record = await reader.GetAsync(account.Id, command.TitleId, cancellationToken);
        if (record is null || record.ItemType != TrackingItemType.Movie)
        {
            return new RemoveWatchedMovieResult(false);
        }

        await writer.RemoveAsync(record, cancellationToken);
        return new RemoveWatchedMovieResult(true);
    }
}
