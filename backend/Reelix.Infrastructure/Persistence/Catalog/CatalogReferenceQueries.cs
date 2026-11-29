using Microsoft.EntityFrameworkCore;
using Reelix.Application.Catalog;
using Reelix.Domain.Catalog;

namespace Reelix.Infrastructure.Persistence.Catalog;

/// <summary>
/// The only reads of <c>catalog_external_references</c> other modules depend on: existence of a
/// title, the episode-series link and the provider data of a reference. The type is compared as the stored lower-case
/// <c>content_type</c>.
/// </summary>
public sealed class CatalogReferenceQueries(ReelixDbContext dbContext)
    : ICatalogTitleExistence, ICatalogReferenceReader
{
    public Task<bool> ExistsAsync(
        Guid id,
        CatalogReferenceType type,
        CancellationToken cancellationToken)
    {
        var contentType = ToContentType(type);
        return dbContext.Set<ExternalCatalogReference>().AnyAsync(
            reference => reference.Id == id && reference.ContentType == contentType,
            cancellationToken);
    }

    public async Task<bool> AllExistAsync(
        IReadOnlyCollection<Guid> ids,
        CatalogReferenceType type,
        CancellationToken cancellationToken)
    {
        var uniqueIds = ids.Distinct().ToArray();
        if (uniqueIds.Length == 0)
        {
            return true;
        }

        var contentType = ToContentType(type);
        var count = await dbContext.Set<ExternalCatalogReference>()
            .Where(reference => uniqueIds.Contains(reference.Id) && reference.ContentType == contentType)
            .Select(reference => reference.Id)
            .Distinct()
            .CountAsync(cancellationToken);
        return count == uniqueIds.Length;
    }

    public Task<bool> EpisodeBelongsToSeriesAsync(
        Guid episodeId,
        Guid seriesId,
        CancellationToken cancellationToken) =>
        dbContext.CatalogEpisodeSeries.AnyAsync(
            link => link.EpisodeId == episodeId && link.SeriesId == seriesId,
            cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, CatalogReferenceInfo>> GetReferencesAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
    {
        var uniqueIds = ids.Distinct().ToArray();
        return await dbContext.Set<ExternalCatalogReference>().AsNoTracking()
            .Where(reference => uniqueIds.Contains(reference.Id))
            .Select(reference => new CatalogReferenceInfo(
                reference.Id,
                reference.Provider,
                reference.ExternalId,
                reference.ContentType))
            .ToDictionaryAsync(reference => reference.Id, cancellationToken);
    }

    public Task<string?> GetSeriesExternalIdAsync(
        Guid seriesId,
        CatalogProvider provider,
        CancellationToken cancellationToken)
    {
        var providerName = provider.ToString().ToLowerInvariant();
        return dbContext.Set<ExternalCatalogReference>()
            .Where(reference =>
                reference.Id == seriesId &&
                reference.ContentType == "series" &&
                reference.Provider == providerName)
            .Select(reference => reference.ExternalId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<int>> GetKnownSeasonNumbersAsync(
        string provider,
        string externalSeriesId,
        CancellationToken cancellationToken)
    {
        var prefix = externalSeriesId + ":";
        var seasonIds = await dbContext.Set<ExternalCatalogReference>().AsNoTracking()
            .Where(season => season.Provider == provider &&
                season.ContentType == "season" && season.ExternalId.StartsWith(prefix))
            .Select(season => season.ExternalId)
            .ToArrayAsync(cancellationToken);
        return seasonIds
            .Select(id => int.TryParse(id[prefix.Length..], out var number) ? (int?)number : null)
            .Where(number => number >= 0)
            .Select(number => number!.Value)
            .Distinct()
            .Order()
            .ToArray();
    }

    private static string ToContentType(CatalogReferenceType type) => type.ToString().ToLowerInvariant();
}
