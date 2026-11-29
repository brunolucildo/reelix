using Reelix.Application.Catalog;
using Reelix.Application.Errors;
using Reelix.Application.Tracking;

namespace Reelix.Api.Tracking;

/// <summary>
/// Parses the query parameters of the Tracking routes as they always were (any letter case,
/// defined values only); an invalid one is the fixed "Parâmetro inválido." problem.
/// </summary>
internal static class TrackingRouteParameters
{
    public static TrackingEntryType? ItemType(string? value)
    {
        if (value is null)
        {
            return null;
        }

        return Enum.TryParse(value, ignoreCase: true, out TrackingEntryType parsed) && Enum.IsDefined(parsed)
            ? parsed
            : throw Invalid();
    }

    public static TrackingHistoryOrder Order(string value)
    {
        if (string.Equals(value, "oldest", StringComparison.OrdinalIgnoreCase))
        {
            return TrackingHistoryOrder.OldestFirst;
        }

        return string.Equals(value, "newest", StringComparison.OrdinalIgnoreCase)
            ? TrackingHistoryOrder.NewestFirst
            : throw Invalid();
    }

    public static CatalogProvider Provider(string value) =>
        Enum.TryParse(value, ignoreCase: true, out CatalogProvider provider) && Enum.IsDefined(provider)
            ? provider
            : throw Invalid();

    private static ValidationError Invalid() =>
        new("Confira os parâmetros e tente novamente.", "Parâmetro inválido.");
}
