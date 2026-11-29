namespace Reelix.Application.Catalog;

/// <summary><c>GET /catalog/discover</c>: popular or upcoming titles of a provider that supports discovery.</summary>
public sealed class DiscoverCatalogUseCase(
    CatalogProviders providers,
    CatalogReferenceService references)
{
    public async Task<DiscoverCatalogResult> ExecuteAsync(
        DiscoverCatalogQuery query,
        CancellationToken cancellationToken)
    {
        CatalogRules.ValidateDiscovery(
            query.ContentType,
            query.Category,
            query.GenreIds,
            query.Page,
            query.Language);
        var result = await providers.GetDiscovery(query.Provider).DiscoverAsync(
            query.ContentType,
            query.Category,
            query.GenreIds,
            query.Page,
            query.Language,
            cancellationToken);
        var titles = await references.RegisterTitlesAsync(query.Provider, result.Items, cancellationToken);

        return new DiscoverCatalogResult(new CatalogDiscoveryPage(
            titles,
            result.Page,
            result.TotalPages,
            result.TotalResults,
            query.Provider,
            query.ContentType,
            query.Category));
    }
}
