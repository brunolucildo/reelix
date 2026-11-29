using System.Globalization;
using Reelix.Application.Catalog;
using Reelix.Application.Errors;

namespace Reelix.Infrastructure.Catalog;

/// <summary>Maps the TMDB payloads to the provider records of the Application; no I/O.</summary>
internal static class TmdbMapping
{
    internal static ProviderCatalogTitle? Map(
        TmdbTitleResponse item,
        CatalogContentType? requestedType)
    {
        var type = requestedType ?? item.MediaType switch
        {
            "movie" => CatalogContentType.Movie,
            "tv" => CatalogContentType.Series,
            _ => (CatalogContentType?)null,
        };
        if (type is null || item.Id <= 0)
        {
            return null;
        }

        var title = type == CatalogContentType.Movie ? item.Title : item.Name;
        if (string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        return new ProviderCatalogTitle(
            item.Id.ToString(CultureInfo.InvariantCulture),
            type.Value,
            title,
            EmptyToNull(type == CatalogContentType.Movie ? item.OriginalTitle : item.OriginalName),
            EmptyToNull(item.Overview),
            item.Genres
                .Select(genre => genre.Name)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Cast<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            ParseDate(type == CatalogContentType.Movie ? item.ReleaseDate : item.FirstAirDate),
            EmptyToNull(item.OriginalLanguage),
            item.Runtime is > 0 ? item.Runtime : null,
            GetImageUrl(item.PosterPath, "w500"),
            GetImageUrl(item.BackdropPath, "w1280"))
        {
            GenreIds = (item.GenreIds.Count > 0
                    ? item.GenreIds
                    : item.Genres.Select(genre => genre.Id).ToList())
                .Where(id => id > 0)
                .Distinct()
                .ToArray(),
        };
    }

    internal static int ParseNumericId(string value)
    {
        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
        {
            throw new CatalogProviderException(
                "catalog_invalid_external_id",
                "Identificadores TMDB devem ser números inteiros positivos.",
                ExternalDependencyFailure.InvalidRequest);
        }

        return id;
    }

    internal static DateOnly? ParseDate(string? value) =>
        DateOnly.TryParseExact(
            value,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var date)
            ? date
            : null;

    internal static string? EmptyToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    internal static string? GetImageUrl(string? path, string size) =>
        string.IsNullOrWhiteSpace(path)
            ? null
            : $"https://image.tmdb.org/t/p/{size}/{path.TrimStart('/')}";

    internal static ProviderCatalogTitle? Map(
        TmdbTitleResponse item,
        CatalogContentType contentType) =>
        Map(item, (CatalogContentType?)contentType);
}
