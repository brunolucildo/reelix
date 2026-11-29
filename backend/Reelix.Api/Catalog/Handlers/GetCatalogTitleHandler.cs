using Reelix.Api.Catalog.Contracts;
using Reelix.Application.Catalog;

namespace Reelix.Api.Catalog.Handlers;

/// <summary>Handler of <c>GET /api/v1/catalog/{provider}/{contentType}/{externalId}</c>.</summary>
internal static class GetCatalogTitleHandler
{
    public static async Task<IResult> HandleAsync(
        GetCatalogTitleUseCase useCase,
        string provider,
        string contentType,
        string externalId,
        string language = CatalogDefaults.Language,
        CancellationToken cancellationToken = default)
    {
        var parsedProvider = CatalogRouteParameters.Provider(provider);
        var parsedType = CatalogRouteParameters.ContentType(contentType);
        var result = await useCase.ExecuteAsync(
            new GetCatalogTitleQuery(parsedProvider, parsedType, externalId, language),
            cancellationToken);
        return result.Title is null
            ? Results.NotFound()
            : Results.Ok(CatalogTitleResponse.From(result.Title));
    }
}
