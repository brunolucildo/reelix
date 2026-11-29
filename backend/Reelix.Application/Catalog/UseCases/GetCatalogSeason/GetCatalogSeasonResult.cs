namespace Reelix.Application.Catalog;

/// <summary>The season, or null when the provider does not know it.</summary>
public sealed record GetCatalogSeasonResult(CatalogSeason? Season);
