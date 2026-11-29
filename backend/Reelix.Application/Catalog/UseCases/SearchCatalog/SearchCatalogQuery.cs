namespace Reelix.Application.Catalog;

public sealed record SearchCatalogQuery(
    CatalogProvider Provider,
    string Text,
    CatalogContentType? ContentType,
    int Page,
    string Language);
