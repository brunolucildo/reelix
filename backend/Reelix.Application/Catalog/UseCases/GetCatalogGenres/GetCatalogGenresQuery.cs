namespace Reelix.Application.Catalog;

public sealed record GetCatalogGenresQuery(
    CatalogProvider Provider,
    CatalogContentType ContentType,
    string Language);
