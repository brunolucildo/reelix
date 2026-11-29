using Reelix.Application.Authentication;
using Reelix.Application.Catalog;
using Reelix.Domain.Tracking;

namespace Reelix.Application.Tracking;

/// <summary>
/// <c>PUT /tracking/movies/{titleId}</c>: the movie must exist in the catalog; the account is
/// ensured and the record is added or its date corrected (idempotent).
/// </summary>
public sealed class MarkMovieWatchedUseCase(
    IUserAccountRepository accounts,
    TrackedContent content,
    ITrackingRecordWriter records,
    TimeProvider clock)
{
    public async Task<MarkMovieWatchedResult> ExecuteAsync(
        MarkMovieWatchedCommand command,
        CancellationToken cancellationToken)
    {
        await content.RequireAsync(command.TitleId, CatalogReferenceType.Movie, cancellationToken);
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        var record = TrackingRecord.CreateMovie(
            account.Id,
            command.TitleId,
            clock.GetUtcNow(),
            command.WatchedAt);
        var saved = await records.AddOrUpdateAsync(record, cancellationToken);
        return new MarkMovieWatchedResult(TrackingHistoryEntry.From(saved));
    }
}
