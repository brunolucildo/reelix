using Reelix.Application.Catalog;

namespace Reelix.Application.Lists;

/// <summary>Capability of the Lists flows: a title can only be listed when the catalog has it with that type.</summary>
public sealed class ListedTitles(ICatalogTitleExistence catalog)
{
    /// <summary>Returns the stored content type of the title, or throws when the catalog does not have it.</summary>
    public async Task<string> RequireAsync(
        Guid titleId,
        CatalogContentType contentType,
        CancellationToken cancellationToken)
    {
        var value = ListedContentType.ToValue(contentType);
        if (titleId == Guid.Empty ||
            !await catalog.ExistsAsync(titleId, ListedContentType.ToReferenceType(value), cancellationToken))
        {
            throw new CatalogTitleNotFoundException();
        }

        return value;
    }
}
