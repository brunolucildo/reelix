namespace Reelix.Application.Catalog;

/// <summary>
/// Capability shared by the catalog flows: gives every provider item its stable internal id
/// (creating the reference when it is new) and records the metadata the other modules read
/// (runtime, genres, the episodes of a series).
/// </summary>
public sealed class CatalogReferenceService(IExternalCatalogReferenceRepository references)
{
    /// <summary>Registers a page of titles and returns them with their internal ids.</summary>
    public async Task<IReadOnlyList<CatalogTitle>> RegisterTitlesAsync(
        CatalogProvider provider,
        IReadOnlyCollection<ProviderCatalogTitle> items,
        CancellationToken cancellationToken)
    {
        var keys = items
            .Select(item => new CatalogReferenceKey(
                item.ExternalId,
                CatalogRules.ToReferenceType(item.ContentType)))
            .Distinct()
            .ToArray();
        IReadOnlyDictionary<CatalogReferenceKey, Guid> ids = new Dictionary<CatalogReferenceKey, Guid>();
        if (keys.Length > 0)
        {
            ids = await references.GetOrCreateIdsAsync(provider, keys, cancellationToken);
            await references.UpdateMetadataAsync(
                provider,
                items.Select(ToMetadataSnapshot).ToArray(),
                cancellationToken);
        }

        return items.Select(item => ToTitle(provider, item, ids)).ToArray();
    }

    /// <summary>Registers one title (details) and returns it with its internal id.</summary>
    public async Task<CatalogTitle> RegisterTitleAsync(
        CatalogProvider provider,
        ProviderCatalogTitle item,
        CancellationToken cancellationToken)
    {
        var key = new CatalogReferenceKey(item.ExternalId, CatalogRules.ToReferenceType(item.ContentType));
        var ids = await references.GetOrCreateIdsAsync(provider, [key], cancellationToken);
        await references.UpdateMetadataAsync(
            provider,
            [ToMetadataSnapshot(item)],
            cancellationToken);
        return ToTitle(provider, item, ids);
    }

    /// <summary>Registers a season, its series and its episodes, and links the episodes to the series.</summary>
    public async Task<CatalogSeason> RegisterSeasonAsync(
        CatalogProvider provider,
        string externalSeriesId,
        ProviderCatalogSeason season,
        CancellationToken cancellationToken)
    {
        var seriesKey = new CatalogReferenceKey(externalSeriesId, CatalogReferenceType.Series);
        var seasonKey = new CatalogReferenceKey(
            $"{externalSeriesId}:{season.SeasonNumber}",
            CatalogReferenceType.Season);
        var episodeKeys = season.Episodes
            .Select(episode => new CatalogReferenceKey(
                episode.ExternalId,
                CatalogReferenceType.Episode))
            .ToArray();
        var ids = await references.GetOrCreateIdsAsync(
            provider,
            [seriesKey, seasonKey, .. episodeKeys],
            cancellationToken);
        var episodeIds = episodeKeys.Select(key => ids[key]).ToArray();
        await references.UpdateMetadataAsync(
            provider,
            season.Episodes.Select(episode => new CatalogMetadataSnapshot(
                new CatalogReferenceKey(episode.ExternalId, CatalogReferenceType.Episode),
                episode.RuntimeMinutes,
                [])).ToArray(),
            cancellationToken);
        await references.LinkEpisodesToSeriesAsync(
            ids[seriesKey],
            episodeIds,
            cancellationToken);

        return new CatalogSeason(
            ids[seasonKey],
            ids[seriesKey],
            provider,
            externalSeriesId,
            season.Title,
            season.SeasonNumber,
            season.ReleaseDate,
            season.Episodes.Select((episode, index) => new CatalogEpisode(
                episodeIds[index],
                episode.ExternalId,
                episode.EpisodeNumber,
                episode.Title,
                episode.Overview,
                episode.ReleaseDate,
                episode.RuntimeMinutes,
                episode.StillUrl)).ToArray());
    }

    private static CatalogMetadataSnapshot ToMetadataSnapshot(ProviderCatalogTitle item) =>
        new(
            new CatalogReferenceKey(item.ExternalId, CatalogRules.ToReferenceType(item.ContentType)),
            item.RuntimeMinutes,
            item.GenreIds);

    private static CatalogTitle ToTitle(
        CatalogProvider provider,
        ProviderCatalogTitle item,
        IReadOnlyDictionary<CatalogReferenceKey, Guid> ids)
    {
        var key = new CatalogReferenceKey(item.ExternalId, CatalogRules.ToReferenceType(item.ContentType));
        return new CatalogTitle(
            ids[key],
            provider,
            item.ExternalId,
            item.ContentType,
            item.Title,
            item.OriginalTitle,
            item.Overview,
            item.Genres,
            item.ReleaseDate,
            item.OriginalLanguage,
            item.RuntimeMinutes,
            item.PosterUrl,
            item.BackdropUrl);
    }
}
