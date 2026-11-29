namespace Reelix.Application.Catalog;

/// <summary><c>GET /catalog/{provider}/series/{externalSeriesId}/seasons</c>.</summary>
public sealed class GetCatalogSeasonsUseCase(CatalogSeasonReader seasons)
{
    public async Task<GetCatalogSeasonsResult> ExecuteAsync(
        GetCatalogSeasonsQuery query,
        CancellationToken cancellationToken) =>
        new(await seasons.GetSeasonsAsync(
            query.Provider,
            query.ExternalSeriesId,
            query.Language,
            cancellationToken));
}
