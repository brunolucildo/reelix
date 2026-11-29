using Reelix.Application.Catalog;

namespace Reelix.Api.Catalog.Contracts;

/// <summary>HTTP contract of a normalized catalog title (search, discovery and details).</summary>
public sealed record CatalogTitleResponse(
    Guid Id,
    CatalogProvider Provider,
    string ExternalId,
    CatalogContentType ContentType,
    string Title,
    string? OriginalTitle,
    string? Overview,
    IReadOnlyList<string> Genres,
    DateOnly? ReleaseDate,
    string? OriginalLanguage,
    int? RuntimeMinutes,
    string? PosterUrl,
    string? BackdropUrl)
{
    public static CatalogTitleResponse From(CatalogTitle title) =>
        new(
            title.Id,
            title.Provider,
            title.ExternalId,
            title.ContentType,
            title.Title,
            title.OriginalTitle,
            title.Overview,
            title.Genres,
            title.ReleaseDate,
            title.OriginalLanguage,
            title.RuntimeMinutes,
            title.PosterUrl,
            title.BackdropUrl);
}

/// <summary>HTTP contract of <c>GET /api/v1/catalog/search</c>.</summary>
public sealed record CatalogSearchPageResponse(
    IReadOnlyList<CatalogTitleResponse> Items,
    int Page,
    int TotalPages,
    int TotalResults,
    CatalogProvider Provider)
{
    public static CatalogSearchPageResponse From(CatalogSearchPage page) =>
        new(
            page.Items.Select(CatalogTitleResponse.From).ToArray(),
            page.Page,
            page.TotalPages,
            page.TotalResults,
            page.Provider);
}

/// <summary>HTTP contract of <c>GET /api/v1/catalog/discover</c>.</summary>
public sealed record CatalogDiscoveryPageResponse(
    IReadOnlyList<CatalogTitleResponse> Items,
    int Page,
    int TotalPages,
    int TotalResults,
    CatalogProvider Provider,
    CatalogContentType ContentType,
    CatalogDiscoveryCategory Category)
{
    public static CatalogDiscoveryPageResponse From(CatalogDiscoveryPage page) =>
        new(
            page.Items.Select(CatalogTitleResponse.From).ToArray(),
            page.Page,
            page.TotalPages,
            page.TotalResults,
            page.Provider,
            page.ContentType,
            page.Category);
}
