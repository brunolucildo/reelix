namespace Reelix.Application.Catalog;

/// <summary>
/// Port exposed by the Catalog: the official genres of a provider, cached for six hours. Used by
/// the genres route and by the onboarding.
/// </summary>
public interface ICatalogGenres
{
    Task<IReadOnlyList<CatalogGenre>> GetGenresAsync(
        CatalogProvider provider,
        CatalogContentType contentType,
        string language,
        CancellationToken cancellationToken);
}
