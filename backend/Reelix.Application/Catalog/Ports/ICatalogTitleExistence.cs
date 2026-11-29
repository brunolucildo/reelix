namespace Reelix.Application.Catalog;

/// <summary>
/// Port exposed by the Catalog to the other modules: "does this title exist in the catalog?".
/// The type is compared as the lower-case <c>content_type</c> of the reference (<c>movie</c>,
/// <c>series</c>, <c>season</c>, <c>episode</c>). Tracking and Lists use it; Ratings and Users
/// adopt it in spec 0016.
/// </summary>
public interface ICatalogTitleExistence
{
    /// <summary>True when a reference with this id and type exists.</summary>
    Task<bool> ExistsAsync(
        Guid id,
        CatalogReferenceType type,
        CancellationToken cancellationToken);

    /// <summary>True when every distinct id exists with this type (true for an empty set).</summary>
    Task<bool> AllExistAsync(
        IReadOnlyCollection<Guid> ids,
        CatalogReferenceType type,
        CancellationToken cancellationToken);
}
