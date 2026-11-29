namespace Reelix.Application.Catalog;

public sealed record GetCatalogSeasonsQuery(
    CatalogProvider Provider,
    string ExternalSeriesId,
    string Language);
