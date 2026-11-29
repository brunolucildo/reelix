namespace Reelix.Application.Catalog;

/// <summary>
/// Port exposed by the Catalog to the other modules: "does this title exist in the catalog?".
/// The type is compared as the lower-case <c>content_type</c> of the reference (<c>movie</c>,
/// <c>series</c>, <c>season</c>, <c>episode</c>). Tracking, Lists, Ratings and Users use it.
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

    /// <summary>True when the catalog links the episode to the series.</summary>
    Task<bool> EpisodeBelongsToSeriesAsync(
        Guid episodeId,
        Guid seriesId,
        CancellationToken cancellationToken);
}
