namespace Reelix.Application.Catalog;

/// <summary>Short-lived cache of provider genre lists; the instance owns its state.</summary>
public interface ICatalogGenreCache
{
    bool TryGet(string key, out IReadOnlyList<CatalogGenre> genres);

    void Set(string key, IReadOnlyList<CatalogGenre> genres, TimeSpan timeToLive);
}
