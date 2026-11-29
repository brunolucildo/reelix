using Reelix.Application.Authentication;
using Reelix.Application.Catalog;
using Reelix.Domain.Tracking;

namespace Reelix.Application.Tracking;

/// <summary>
/// <c>GET /tracking/movies/{titleId}</c>: whether the movie is in the history. It never writes:
/// a subject without an account has not watched anything.
/// </summary>
public sealed class GetMovieTrackingStatusUseCase(
    IUserAccountRepository accounts,
    TrackedContent content,
    ITrackingRecordReader records)
{
    public async Task<GetMovieTrackingStatusResult> ExecuteAsync(
        GetMovieTrackingStatusQuery query,
        CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        await content.RequireAsync(query.TitleId, CatalogReferenceType.Movie, cancellationToken);
        if (account is null)
        {
            return new GetMovieTrackingStatusResult(false);
        }

        var record = await records.GetAsync(account.Id, query.TitleId, cancellationToken);
        return new GetMovieTrackingStatusResult(record is { ItemType: TrackingItemType.Movie });
    }
}
