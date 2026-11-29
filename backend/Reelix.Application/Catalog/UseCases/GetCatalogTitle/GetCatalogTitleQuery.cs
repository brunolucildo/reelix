namespace Reelix.Application.Catalog;

public sealed record GetCatalogTitleQuery(
    CatalogProvider Provider,
    CatalogContentType ContentType,
    string ExternalId,
    string Language);
