using Reelix.Application.Common;

namespace Reelix.Application.Catalog;

/// <summary>Input rules shared by the catalog flows; each failure is a 400 with its own text.</summary>
internal static class CatalogRules
{
    public static void ValidateSearch(string query, int page, string language)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Trim().Length > 200)
        {
            throw new ArgumentException("A busca deve ter entre 1 e 200 caracteres.", nameof(query));
        }

        PageRequest.ValidatePage(page, PagePolicy.Catalog);
        ValidateLanguage(language);
    }

    public static void ValidateDiscovery(
        CatalogContentType contentType,
        CatalogDiscoveryCategory category,
        IReadOnlyCollection<int> genreIds,
        int page,
        string language)
    {
        ArgumentNullException.ThrowIfNull(genreIds);
        if (!Enum.IsDefined(contentType) || !Enum.IsDefined(category))
        {
            throw new ArgumentException("Informe um tipo de conteúdo e uma seção válidos.");
        }

        PageRequest.ValidatePage(page, PagePolicy.Catalog);

        if (genreIds.Count > 20 || genreIds.Any(id => id <= 0) ||
            genreIds.Distinct().Count() != genreIds.Count)
        {
            throw new ArgumentException("Informe até 20 gêneros válidos e sem repetições.", nameof(genreIds));
        }

        ValidateLanguage(language);
    }

    public static void ValidateExternalId(string externalId)
    {
        if (string.IsNullOrWhiteSpace(externalId) || externalId.Length > 64)
        {
            throw new ArgumentException("Informe um identificador externo válido.", nameof(externalId));
        }
    }

    public static void ValidateLanguage(string language)
    {
        if (string.IsNullOrWhiteSpace(language) || language.Length > 16)
        {
            throw new ArgumentException("Informe um código de idioma válido.", nameof(language));
        }
    }

    public static void ValidateSeasonNumber(int seasonNumber)
    {
        if (seasonNumber < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(seasonNumber), "O número da temporada não pode ser negativo.");
        }
    }

    public static CatalogReferenceType ToReferenceType(CatalogContentType contentType) =>
        contentType == CatalogContentType.Movie
            ? CatalogReferenceType.Movie
            : CatalogReferenceType.Series;
}
