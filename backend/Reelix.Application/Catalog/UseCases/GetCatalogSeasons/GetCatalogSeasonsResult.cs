namespace Reelix.Application.Catalog;

/// <summary>The seasons, or null when the provider does not know the series.</summary>
public sealed record GetCatalogSeasonsResult(IReadOnlyList<CatalogSeasonSummary>? Seasons);
