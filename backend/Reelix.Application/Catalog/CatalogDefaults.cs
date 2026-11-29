namespace Reelix.Application.Catalog;

/// <summary>
/// The language and provider the catalog is read with when a flow does not ask for one (the
/// progress of a series, the genres of the onboarding). One named place, reused by every module.
/// </summary>
public static class CatalogDefaults
{
    public const string Language = "pt-BR";

    public const CatalogProvider Provider = CatalogProvider.Tmdb;
}
