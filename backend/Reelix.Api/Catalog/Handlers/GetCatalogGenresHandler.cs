using Reelix.Api.Catalog.Contracts;
using Reelix.Application.Catalog;

namespace Reelix.Api.Catalog.Handlers;

/// <summary>Handler of <c>GET /api/v1/catalog/genres</c>.</summary>
internal static class GetCatalogGenresHandler
{
    public static async Task<IResult> HandleAsync(
        GetCatalogGenresUseCase useCase,
        string type = "movie",
        string provider = "tmdb",
        string language = CatalogDefaults.Language,
        CancellationToken cancellationToken = default)
    {
        var parsedProvider = CatalogRouteParameters.Provider(provider);
        var parsedType = CatalogRouteParameters.ContentType(type);
        var result = await useCase.ExecuteAsync(
            new GetCatalogGenresQuery(parsedProvider, parsedType, language),
            cancellationToken);
        return Results.Ok(CatalogGenreResponse.From(result.Genres));
    }
}
