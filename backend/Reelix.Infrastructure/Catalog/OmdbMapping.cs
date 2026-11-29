using System.Globalization;
using Reelix.Application.Catalog;

namespace Reelix.Infrastructure.Catalog;

/// <summary>Parses the OMDb payload values (types, dates, runtimes, counts); no I/O.</summary>
internal static class OmdbMapping
{
    internal static string ToOmdbType(CatalogContentType contentType) =>
        contentType == CatalogContentType.Movie ? "movie" : "series";

    internal static bool TryParseOmdbType(string? value, out CatalogContentType type)
    {
        if (string.Equals(value, "movie", StringComparison.OrdinalIgnoreCase))
        {
            type = CatalogContentType.Movie;
            return true;
        }

        if (string.Equals(value, "series", StringComparison.OrdinalIgnoreCase))
        {
            type = CatalogContentType.Series;
            return true;
        }

        type = default;
        return false;
    }

    internal static IReadOnlyList<string> ParseGenres(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

    internal static string? ParseValue(string? value) =>
        string.IsNullOrWhiteSpace(value) ||
        string.Equals(value, "N/A", StringComparison.OrdinalIgnoreCase)
            ? null
            : value;

    internal static DateOnly? ParseDate(string? value) =>
        DateOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    internal static int? ParseRuntime(string? value)
    {
        var minutes = value?.Split(' ', StringSplitOptions.TrimEntries)[0];
        return int.TryParse(minutes, NumberStyles.None, CultureInfo.InvariantCulture, out var runtime) &&
            runtime > 0
                ? runtime
                : null;
    }

    internal static int ParsePositiveInt(string? value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) &&
        number > 0
            ? number
            : 0;

    internal static int? ParseNonNegativeInt(string? value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) &&
        number >= 0
            ? number
            : null;

    internal static int? ParseOptionalPositiveInt(string? value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) &&
        number > 0
            ? number
            : null;

    internal static bool IsSuccessful(string? value) =>
        string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
}
