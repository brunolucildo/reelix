namespace Reelix.Application.Catalog;

/// <summary>
/// Port exposed by the Catalog: the seasons of a series addressed by its internal id, read in the
/// default language (<see cref="CatalogDefaults.Language"/>). Null when the series has no external
/// id for the provider or the provider does not know it.
/// </summary>
public interface ICatalogSeriesSeasons
{
    Task<IReadOnlyList<CatalogSeasonSummary>?> GetSeasonsAsync(
        Guid seriesId,
        CatalogProvider provider,
        CancellationToken cancellationToken);

    Task<CatalogSeason?> GetSeasonAsync(
        Guid seriesId,
        int seasonNumber,
        CatalogProvider provider,
        CancellationToken cancellationToken);
}
