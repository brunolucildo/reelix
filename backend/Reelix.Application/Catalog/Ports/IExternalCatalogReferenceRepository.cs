namespace Reelix.Application.Catalog;

public interface IExternalCatalogReferenceRepository
{
    Task<IReadOnlyDictionary<CatalogReferenceKey, Guid>> GetOrCreateIdsAsync(
        CatalogProvider provider,
        IReadOnlyCollection<CatalogReferenceKey> references,
        CancellationToken cancellationToken);

    Task UpdateMetadataAsync(
        CatalogProvider provider,
        IReadOnlyCollection<CatalogMetadataSnapshot> snapshots,
        CancellationToken cancellationToken);

    Task LinkEpisodesToSeriesAsync(
        Guid seriesId,
        IReadOnlyCollection<Guid> episodeIds,
        CancellationToken cancellationToken);
}
