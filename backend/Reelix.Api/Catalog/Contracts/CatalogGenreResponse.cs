using Reelix.Application.Catalog;

namespace Reelix.Api.Catalog.Contracts;

/// <summary>HTTP contract of one genre of <c>GET /api/v1/catalog/genres</c>.</summary>
public sealed record CatalogGenreResponse(int Id, string Name)
{
    public static IReadOnlyList<CatalogGenreResponse> From(IReadOnlyList<CatalogGenre> genres) =>
        genres.Select(genre => new CatalogGenreResponse(genre.Id, genre.Name)).ToArray();
}
