namespace Reelix.Application.Catalog;

/// <summary><c>GET /catalog/{provider}/series/{externalSeriesId}/seasons/{seasonNumber}</c>.</summary>
public sealed class GetCatalogSeasonUseCase(CatalogSeasonReader seasons)
{
    public async Task<GetCatalogSeasonResult> ExecuteAsync(
        GetCatalogSeasonQuery query,
        CancellationToken cancellationToken) =>
        new(await seasons.GetSeasonAsync(
            query.Provider,
            query.ExternalSeriesId,
            query.SeasonNumber,
            query.Language,
            cancellationToken));
}
