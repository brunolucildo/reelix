namespace Reelix.Application.Catalog;

public sealed record GetCatalogSeasonQuery(
    CatalogProvider Provider,
    string ExternalSeriesId,
    int SeasonNumber,
    string Language);
