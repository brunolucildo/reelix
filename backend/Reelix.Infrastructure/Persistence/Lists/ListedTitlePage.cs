using Reelix.Application.Catalog;
using Reelix.Application.Lists;

namespace Reelix.Infrastructure.Persistence.Lists;

/// <summary>A listed title as stored by Lists, before the catalog reference is added.</summary>
internal sealed record ListedRow(Guid TitleId, string ContentType, DateTimeOffset? AddedAt, int? Position);

/// <summary>
/// Adds the provider and external id to a page already cut by Lists, through the Catalog port; the
/// foreign keys guarantee every listed title has a reference, so the page keeps its rows and order.
/// </summary>
internal static class ListedTitlePage
{
    public static async Task<IReadOnlyList<TitleListItem>> WithReferencesAsync(
        this IReadOnlyList<ListedRow> rows,
        ICatalogReferenceReader catalog,
        CancellationToken cancellationToken)
    {
        var references = await catalog.GetReferencesAsync(rows.Select(row => row.TitleId).ToArray(), cancellationToken);
        return rows
            .Select(row => new TitleListItem(
                row.TitleId,
                row.ContentType,
                references[row.TitleId].Provider,
                references[row.TitleId].ExternalId,
                row.AddedAt,
                row.Position))
            .ToArray();
    }
}
