namespace Reelix.Application.Catalog;

public interface ICatalogProvider
{
    CatalogProvider Provider { get; }

    Task<ProviderCatalogPage> SearchAsync(
        string query,
        CatalogContentType? contentType,
        int page,
        string language,
        CancellationToken cancellationToken);

    Task<ProviderCatalogTitle?> GetDetailsAsync(
        CatalogContentType contentType,
        string externalId,
        string language,
        CancellationToken cancellationToken);

    Task<ProviderCatalogSeason?> GetSeasonAsync(
        string externalSeriesId,
        int seasonNumber,
        string language,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ProviderCatalogSeasonSummary>?> GetSeasonsAsync(
        string externalSeriesId,
        string language,
        CancellationToken cancellationToken);
}
