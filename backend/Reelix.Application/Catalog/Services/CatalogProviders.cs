using Reelix.Application.Errors;

namespace Reelix.Application.Catalog;

/// <summary>Picks the registered adapter of a provider; an unknown provider is an invalid request.</summary>
public sealed class CatalogProviders(IEnumerable<ICatalogProvider> providers)
{
    public ICatalogProvider Get(CatalogProvider provider) =>
        providers.SingleOrDefault(candidate => candidate.Provider == provider)
        ?? throw new CatalogProviderException(
            "catalog_provider_not_supported",
            $"O provedor de catálogo {provider} não está disponível.",
            ExternalDependencyFailure.InvalidRequest);

    public ICatalogDiscoveryProvider GetDiscovery(CatalogProvider provider) =>
        Get(provider) as ICatalogDiscoveryProvider
        ?? throw new CatalogProviderException(
            "catalog_discovery_not_supported",
            "A descoberta não está disponível para este provedor de catálogo.",
            ExternalDependencyFailure.InvalidRequest);
}
