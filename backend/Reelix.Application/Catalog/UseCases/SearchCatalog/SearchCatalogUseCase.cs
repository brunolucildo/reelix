namespace Reelix.Application.Catalog;

/// <summary><c>GET /catalog/search</c>: searches a provider and registers the titles it returns.</summary>
public sealed class SearchCatalogUseCase(
    CatalogProviders providers,
    CatalogReferenceService references)
{
    public async Task<SearchCatalogResult> ExecuteAsync(
        SearchCatalogQuery query,
        CancellationToken cancellationToken)
    {
        CatalogRules.ValidateSearch(query.Text, query.Page, query.Language);
        var result = await providers.Get(query.Provider).SearchAsync(
            query.Text.Trim(),
            query.ContentType,
            query.Page,
            query.Language,
            cancellationToken);
        var titles = await references.RegisterTitlesAsync(query.Provider, result.Items, cancellationToken);

        return new SearchCatalogResult(new CatalogSearchPage(
            titles,
            result.Page,
            result.TotalPages,
            result.TotalResults,
            query.Provider));
    }
}
