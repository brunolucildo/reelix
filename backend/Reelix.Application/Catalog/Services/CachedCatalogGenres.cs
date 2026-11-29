using Reelix.Application.Errors;

namespace Reelix.Application.Catalog;

/// <summary>
/// Implements <see cref="ICatalogGenres"/>: the genre list of a provider, kept for six hours per
/// provider, content type and language. Failures are not cached.
/// </summary>
public sealed class CachedCatalogGenres(
    IEnumerable<ICatalogGenreProvider> providers,
    ICatalogGenreCache cache) : ICatalogGenres
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(6);

    public Task<IReadOnlyList<CatalogGenre>> GetGenresAsync(
        CatalogProvider provider,
        CatalogContentType contentType,
        string language,
        CancellationToken cancellationToken)
    {
        CatalogRules.ValidateLanguage(language);

        var catalogProvider = providers.SingleOrDefault(candidate => candidate.Provider == provider)
            ?? throw new CatalogProviderException(
                "catalog_provider_not_supported",
                $"O provedor de catálogo {provider} não oferece lista de gêneros.",
                ExternalDependencyFailure.InvalidRequest);
        var key = $"catalog-genres:{provider}:{contentType}:{language}";
        if (cache.TryGet(key, out var cached))
        {
            return Task.FromResult(cached);
        }

        return FetchAndCacheAsync(key, catalogProvider, contentType, language, cancellationToken);
    }

    private async Task<IReadOnlyList<CatalogGenre>> FetchAndCacheAsync(
        string key,
        ICatalogGenreProvider provider,
        CatalogContentType contentType,
        string language,
        CancellationToken cancellationToken)
    {
        var genres = await provider.GetGenresAsync(contentType, language, cancellationToken);
        cache.Set(key, genres, CacheDuration);
        return genres;
    }
}
