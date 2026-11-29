using Microsoft.AspNetCore.Mvc;
using Reelix.Api.Catalog.Contracts;
using Reelix.Application.Catalog;

namespace Reelix.Api.Catalog.Handlers;

/// <summary>Handler of <c>GET /api/v1/catalog/discover</c>.</summary>
internal static class DiscoverCatalogHandler
{
    public static async Task<IResult> HandleAsync(
        DiscoverCatalogUseCase useCase,
        string type,
        string section,
        [FromQuery] int[]? genreIds = null,
        int page = 1,
        string provider = "tmdb",
        string language = CatalogDefaults.Language,
        CancellationToken cancellationToken = default)
    {
        if (!CatalogRouteParameters.TryParse(provider, out CatalogProvider parsedProvider) ||
            !CatalogRouteParameters.TryParse(type, out CatalogContentType parsedType) ||
            !CatalogRouteParameters.TryParse(section, out CatalogDiscoveryCategory category))
        {
            throw CatalogRouteParameters.InvalidDiscoveryParameter();
        }

        var result = await useCase.ExecuteAsync(
            new DiscoverCatalogQuery(parsedProvider, parsedType, category, genreIds ?? [], page, language),
            cancellationToken);
        return Results.Ok(CatalogDiscoveryPageResponse.From(result.Page));
    }
}
