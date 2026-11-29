namespace Reelix.Application.Catalog;

/// <summary>Provider and external id of a catalog reference, as stored (lower-case provider and type).</summary>
public sealed record CatalogReferenceInfo(
    Guid Id,
    string Provider,
    string ExternalId,
    string ContentType);

/// <summary>
/// Port exposed by the Catalog to read what it knows about its references, so other modules do
/// not query the catalog tables themselves.
/// </summary>
public interface ICatalogReferenceReader
{
    /// <summary>The references with these ids, keyed by id; unknown ids are absent.</summary>
    Task<IReadOnlyDictionary<Guid, CatalogReferenceInfo>> GetReferencesAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken);

    /// <summary>The external id of a series of the given provider, or null.</summary>
    Task<string?> GetSeriesExternalIdAsync(
        Guid seriesId,
        CatalogProvider provider,
        CancellationToken cancellationToken);

    /// <summary>
    /// The season numbers (zero or more, distinct, ascending) the catalog has already seen for a
    /// series, from the season references <c>&lt;externalSeriesId&gt;:&lt;number&gt;</c>.
    /// </summary>
    Task<IReadOnlyList<int>> GetKnownSeasonNumbersAsync(
        string provider,
        string externalSeriesId,
        CancellationToken cancellationToken);
}
