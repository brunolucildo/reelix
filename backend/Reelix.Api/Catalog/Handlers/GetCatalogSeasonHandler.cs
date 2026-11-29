using Reelix.Api.Catalog.Contracts;
using Reelix.Application.Catalog;

namespace Reelix.Api.Catalog.Handlers;

/// <summary>Handler of <c>GET /api/v1/catalog/{provider}/series/{externalSeriesId}/seasons/{seasonNumber}</c>.</summary>
internal static class GetCatalogSeasonHandler
{
    public static async Task<IResult> HandleAsync(
        GetCatalogSeasonUseCase useCase,
        string provider,
        string externalSeriesId,
        int seasonNumber,
        string language = CatalogDefaults.Language,
        CancellationToken cancellationToken = default)
    {
        var parsedProvider = CatalogRouteParameters.Provider(provider);
        var result = await useCase.ExecuteAsync(
            new GetCatalogSeasonQuery(parsedProvider, externalSeriesId, seasonNumber, language),
            cancellationToken);
        return result.Season is null
            ? Results.NotFound()
            : Results.Ok(CatalogSeasonResponse.From(result.Season));
    }
}
