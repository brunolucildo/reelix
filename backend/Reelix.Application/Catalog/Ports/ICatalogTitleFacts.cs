namespace Reelix.Application.Catalog;

/// <summary>What the catalog knows about a title that statistics depend on.</summary>
public sealed record CatalogTitleFacts(
    Guid Id,
    string Provider,
    int? RuntimeMinutes,
    int MetadataVersion,
    DateTimeOffset? MetadataUpdatedAt,
    IReadOnlyList<int> GenreIds);

/// <summary>Port exposed by the Catalog to Gamification: facts of the given references, keyed by id.</summary>
public interface ICatalogTitleFacts
{
    Task<IReadOnlyDictionary<Guid, CatalogTitleFacts>> GetFactsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken);
}
