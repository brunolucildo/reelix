using Reelix.Application.Authentication;
using Reelix.Application.Catalog;
using Reelix.Application.Common;

namespace Reelix.Application.Tracking;

/// <summary>
/// <c>GET /tracking/history</c>: a page of the watch history with the provider data of each title.
/// It never writes: a subject without an account gets an empty page.
/// </summary>
public sealed class GetWatchHistoryUseCase(
    IUserAccountRepository accounts,
    ITrackingRecordReader records,
    ICatalogReferenceReader catalog)
{
    public async Task<GetWatchHistoryResult> ExecuteAsync(
        GetWatchHistoryQuery query,
        CancellationToken cancellationToken)
    {
        PageRequest.Validate(query.Page, query.PageSize, PagePolicy.Tracking);
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        if (account is null)
        {
            return new GetWatchHistoryResult(TrackingPage<TrackingHistoryEntry>.Empty(query.Page, query.PageSize));
        }

        var page = await records.GetHistoryAsync(
            account.Id,
            query.Type is { } type ? TrackingEntryTypes.ToDomain(type) : null,
            query.Page,
            query.PageSize,
            query.Order,
            cancellationToken);
        var referenceIds = page.Items
            .SelectMany(item => item.SeriesId is { } seriesId
                ? new[] { item.TargetId, seriesId }
                : new[] { item.TargetId })
            .Distinct()
            .ToArray();
        var references = await catalog.GetReferencesAsync(referenceIds, cancellationToken);
        var items = page.Items.Select(item =>
        {
            references.TryGetValue(item.TargetId, out var target);
            CatalogReferenceInfo? series = null;
            if (item.SeriesId is { } seriesId)
            {
                references.TryGetValue(seriesId, out series);
            }

            var title = item.Type == TrackingEntryType.Movie ? target : series;
            return item with
            {
                Provider = title?.Provider,
                ExternalId = item.Type == TrackingEntryType.Movie ? target?.ExternalId : null,
                SeriesExternalId = series?.ExternalId,
            };
        }).ToArray();

        return new GetWatchHistoryResult(page with { Items = items });
    }
}
