using Reelix.Application.Authentication;
using Reelix.Application.Catalog;
using Reelix.Application.Common;

namespace Reelix.Application.Ratings;

/// <summary>
/// <c>GET /ratings/mine</c>: the caller's ratings (private ones included) with the catalog
/// reference of each target and series. It never writes: no account, no ratings.
/// </summary>
public sealed class GetOwnRatingsUseCase(
    IUserAccountRepository accounts,
    IRatingStore ratings,
    ICatalogReferenceReader catalog)
{
    public async Task<GetOwnRatingsResult> ExecuteAsync(
        GetOwnRatingsQuery query,
        CancellationToken cancellationToken)
    {
        PageRequest.Validate(query.Page, query.PageSize, PagePolicy.Ratings);
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        if (account is null)
        {
            return new GetOwnRatingsResult(new OwnRatingsPage([], query.Page, query.PageSize, 0));
        }

        var page = await ratings.GetOwnPageAsync(account.Id, query.Page, query.PageSize, cancellationToken);
        var referenceIds = page.Items
            .Select(rating => rating.TargetId)
            .Concat(page.Items.Where(rating => rating.SeriesId.HasValue).Select(rating => rating.SeriesId!.Value))
            .ToArray();
        var references = await catalog.GetReferencesAsync(referenceIds, cancellationToken);
        var items = page.Items
            .Select(rating =>
            {
                var target = references[rating.TargetId];
                return new OwnRatingEntry(
                    rating.Id,
                    rating.TargetId,
                    rating.TargetType.ToApplication(),
                    rating.Score,
                    rating.Audience.ToApplication(),
                    rating.UpdatedAt,
                    target.Provider,
                    target.ExternalId,
                    rating.SeriesId is { } seriesId ? references[seriesId].ExternalId : null);
            })
            .ToArray();
        return new GetOwnRatingsResult(new OwnRatingsPage(items, query.Page, query.PageSize, page.TotalCount));
    }
}
