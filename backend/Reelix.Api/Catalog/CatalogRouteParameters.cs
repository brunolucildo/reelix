using Reelix.Application.Catalog;
using Reelix.Application.Errors;

namespace Reelix.Api.Catalog;

/// <summary>
/// Parses the provider, content type and discovery section of the catalog routes as they always
/// were (any letter case, defined values only) and words the fixed 400 problems of those routes.
/// </summary>
internal static class CatalogRouteParameters
{
    public static CatalogProvider Provider(string value) =>
        TryParse(value, out CatalogProvider provider) ? provider : throw InvalidParameter();

    public static CatalogContentType ContentType(string value) =>
        TryParse(value, out CatalogContentType contentType) ? contentType : throw InvalidParameter();

    public static bool TryParse<TEnum>(string? value, out TEnum parsed)
        where TEnum : struct, Enum =>
        Enum.TryParse(value, ignoreCase: true, out parsed) && Enum.IsDefined(parsed);

    public static ValidationError InvalidParameter() =>
        new(
            "Use o provedor 'tmdb' ou 'omdb' e o tipo de conteúdo 'movie' ou 'series'.",
            "Provedor ou tipo de conteúdo inválido.");

    public static ValidationError InvalidDiscoveryParameter() =>
        new(
            "Use o provedor 'tmdb', um tipo válido e a seção 'popular' ou 'upcoming'.",
            "Parâmetro de descoberta inválido.");
}
