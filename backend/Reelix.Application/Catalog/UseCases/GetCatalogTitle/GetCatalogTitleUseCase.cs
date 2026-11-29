namespace Reelix.Application.Catalog;

/// <summary><c>GET /catalog/{provider}/{contentType}/{externalId}</c>: normalized details of a title.</summary>
public sealed class GetCatalogTitleUseCase(
    CatalogProviders providers,
    CatalogReferenceService references)
{
    public async Task<GetCatalogTitleResult> ExecuteAsync(
        GetCatalogTitleQuery query,
        CancellationToken cancellationToken)
    {
        CatalogRules.ValidateExternalId(query.ExternalId);
        CatalogRules.ValidateLanguage(query.Language);

        var item = await providers.Get(query.Provider).GetDetailsAsync(
            query.ContentType,
            query.ExternalId.Trim(),
            query.Language,
            cancellationToken);
        return new GetCatalogTitleResult(item is null
            ? null
            : await references.RegisterTitleAsync(query.Provider, item, cancellationToken));
    }
}
