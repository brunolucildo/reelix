using Reelix.Application.Authentication;
using Reelix.Application.Catalog;
using Reelix.Application.Common;

namespace Reelix.Application.Tracking;

/// <summary>
/// <c>GET /tracking/series</c>: the series with watched episodes, with their provider data and the
/// season numbers the catalog knows. It never writes.
/// </summary>
public sealed class GetTrackedSeriesUseCase(
    IUserAccountRepository accounts,
    ITrackingRecordReader records,
    ICatalogReferenceReader catalog)
{
    public async Task<GetTrackedSeriesResult> ExecuteAsync(
        GetTrackedSeriesQuery query,
        CancellationToken cancellationToken)
    {
        PageRequest.Validate(query.Page, query.PageSize, PagePolicy.Tracking);
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        if (account is null)
        {
            return new GetTrackedSeriesResult(TrackingPage<TrackedSeries>.Empty(query.Page, query.PageSize));
        }

        var page = await records.GetSeriesAsync(account.Id, query.Page, query.PageSize, cancellationToken);
        var references = await catalog.GetReferencesAsync(
            page.Items.Select(item => item.SeriesId).ToArray(),
            cancellationToken);
        var items = new List<TrackedSeries>(page.Items.Count);
        foreach (var item in page.Items)
        {
            if (!references.TryGetValue(item.SeriesId, out var reference))
            {
                items.Add(item);
                continue;
            }

            var seasons = await catalog.GetKnownSeasonNumbersAsync(
                reference.Provider,
                reference.ExternalId,
                cancellationToken);
            items.Add(item with
            {
                Provider = reference.Provider,
                ExternalId = reference.ExternalId,
                KnownSeasonNumbers = seasons,
            });
        }

        return new GetTrackedSeriesResult(page with { Items = items });
    }
}
