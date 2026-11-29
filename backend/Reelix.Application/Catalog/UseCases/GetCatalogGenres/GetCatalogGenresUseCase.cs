namespace Reelix.Application.Catalog;

/// <summary><c>GET /catalog/genres</c>: the official genres of a provider (cached).</summary>
public sealed class GetCatalogGenresUseCase(ICatalogGenres genres)
{
    public async Task<GetCatalogGenresResult> ExecuteAsync(
        GetCatalogGenresQuery query,
        CancellationToken cancellationToken) =>
        new(await genres.GetGenresAsync(
            query.Provider,
            query.ContentType,
            query.Language,
            cancellationToken));
}
