namespace Reelix.Application.Catalog;

public interface ICatalogGenreProvider
{
    CatalogProvider Provider { get; }

    Task<IReadOnlyList<CatalogGenre>> GetGenresAsync(
        CatalogContentType contentType,
        string language,
        CancellationToken cancellationToken);
}
