namespace Reelix.Application.Catalog;

/// <summary>The title, or null when the provider does not know it.</summary>
public sealed record GetCatalogTitleResult(CatalogTitle? Title);
