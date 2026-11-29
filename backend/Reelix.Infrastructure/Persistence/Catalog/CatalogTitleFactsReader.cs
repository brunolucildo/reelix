using Microsoft.EntityFrameworkCore;
using Reelix.Application.Catalog;

namespace Reelix.Infrastructure.Persistence.Catalog;

/// <summary>Reads the runtime, metadata version and genres of catalog references for statistics.</summary>
public sealed class CatalogTitleFactsReader(ReelixDbContext dbContext) : ICatalogTitleFacts
{
    public async Task<IReadOnlyDictionary<Guid, CatalogTitleFacts>> GetFactsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
    {
        var uniqueIds = ids.Distinct().ToArray();
        if (uniqueIds.Length == 0)
        {
            return new Dictionary<Guid, CatalogTitleFacts>();
        }

        var references = await dbContext.ExternalCatalogReferences.AsNoTracking()
            .Where(reference => uniqueIds.Contains(reference.Id))
            .Select(reference => new
            {
                reference.Id,
                reference.Provider,
                reference.RuntimeMinutes,
                reference.MetadataVersion,
                reference.MetadataUpdatedAt,
            })
            .ToArrayAsync(cancellationToken);
        var genres = (await dbContext.CatalogReferenceGenres.AsNoTracking()
                .Where(genre => uniqueIds.Contains(genre.CatalogReferenceId))
                .Select(genre => new { genre.CatalogReferenceId, genre.GenreId })
                .ToArrayAsync(cancellationToken))
            .ToLookup(genre => genre.CatalogReferenceId, genre => genre.GenreId);
        return references.ToDictionary(
            reference => reference.Id,
            reference => new CatalogTitleFacts(
                reference.Id,
                reference.Provider,
                reference.RuntimeMinutes,
                reference.MetadataVersion,
                reference.MetadataUpdatedAt,
                genres[reference.Id].ToArray()));
    }
}
