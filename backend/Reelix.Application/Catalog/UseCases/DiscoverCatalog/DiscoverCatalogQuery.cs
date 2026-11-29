namespace Reelix.Application.Catalog;

public sealed record DiscoverCatalogQuery(
    CatalogProvider Provider,
    CatalogContentType ContentType,
    CatalogDiscoveryCategory Category,
    IReadOnlyCollection<int> GenreIds,
    int Page,
    string Language);
