using Reelix.Api.Catalog.Contracts;
using Reelix.Application.Catalog;

namespace Reelix.Api.Catalog.Handlers;

/// <summary>Handler of <c>GET /api/v1/catalog/{provider}/series/{externalSeriesId}/seasons</c>.</summary>
internal static class GetCatalogSeasonsHandler
{
    public static async Task<IResult> HandleAsync(
        GetCatalogSeasonsUseCase useCase,
        string provider,
        string externalSeriesId,
        string language = CatalogDefaults.Language,
        CancellationToken cancellationToken = default)
    {
        var parsedProvider = CatalogRouteParameters.Provider(provider);
        var result = await useCase.ExecuteAsync(
            new GetCatalogSeasonsQuery(parsedProvider, externalSeriesId, language),
            cancellationToken);
        return result.Seasons is null
            ? Results.NotFound()
            : Results.Ok(CatalogSeasonSummaryResponse.From(result.Seasons));
    }
}
