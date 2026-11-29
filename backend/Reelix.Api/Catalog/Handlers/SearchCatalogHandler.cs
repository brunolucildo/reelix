using Reelix.Api.Catalog.Contracts;
using Reelix.Application.Catalog;

namespace Reelix.Api.Catalog.Handlers;

/// <summary>Handler of <c>GET /api/v1/catalog/search</c>.</summary>
internal static class SearchCatalogHandler
{
    public static async Task<IResult> HandleAsync(
        SearchCatalogUseCase useCase,
        string query,
        string? type = null,
        string provider = "tmdb",
        int page = 1,
        string language = CatalogDefaults.Language,
        CancellationToken cancellationToken = default)
    {
        var parsedProvider = CatalogRouteParameters.Provider(provider);
        CatalogContentType? contentType = type is null ? null : CatalogRouteParameters.ContentType(type);
        var result = await useCase.ExecuteAsync(
            new SearchCatalogQuery(parsedProvider, query, contentType, page, language),
            cancellationToken);
        return Results.Ok(CatalogSearchPageResponse.From(result.Page));
    }
}
