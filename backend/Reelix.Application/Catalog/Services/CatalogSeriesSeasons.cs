namespace Reelix.Application.Catalog;

/// <summary>
/// Implements <see cref="ICatalogSeriesSeasons"/> inside the Catalog: resolves the external id of
/// the series and reads it in <see cref="CatalogDefaults.Language"/>.
/// </summary>
public sealed class CatalogSeriesSeasons(
    ICatalogReferenceReader references,
    CatalogSeasonReader seasons) : ICatalogSeriesSeasons
{
    public async Task<IReadOnlyList<CatalogSeasonSummary>?> GetSeasonsAsync(
        Guid seriesId,
        CatalogProvider provider,
        CancellationToken cancellationToken)
    {
        var externalId = await references.GetSeriesExternalIdAsync(seriesId, provider, cancellationToken);
        return externalId is null
            ? null
            : await seasons.GetSeasonsAsync(provider, externalId, CatalogDefaults.Language, cancellationToken);
    }

    public async Task<CatalogSeason?> GetSeasonAsync(
        Guid seriesId,
        int seasonNumber,
        CatalogProvider provider,
        CancellationToken cancellationToken)
    {
        var externalId = await references.GetSeriesExternalIdAsync(seriesId, provider, cancellationToken);
        return externalId is null
            ? null
            : await seasons.GetSeasonAsync(
                provider,
                externalId,
                seasonNumber,
                CatalogDefaults.Language,
                cancellationToken);
    }
}
