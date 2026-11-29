namespace Reelix.Application.Catalog;

public interface ICatalogDiscoveryProvider
{
    CatalogProvider Provider { get; }

    Task<ProviderCatalogPage> DiscoverAsync(
        CatalogContentType contentType,
        CatalogDiscoveryCategory category,
        IReadOnlyCollection<int> genreIds,
        int page,
        string language,
        CancellationToken cancellationToken);
}
