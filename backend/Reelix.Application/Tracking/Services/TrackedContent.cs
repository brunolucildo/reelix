using Reelix.Application.Catalog;

namespace Reelix.Application.Tracking;

/// <summary>
/// Capability of the Tracking flows over the Catalog ports: a tracked id must exist in the catalog
/// with the expected type, and a season is read by the internal id of its series.
/// </summary>
public sealed class TrackedContent(
    ICatalogTitleExistence catalog,
    ICatalogSeriesSeasons seasons)
{
    public async Task RequireAsync(
        Guid id,
        CatalogReferenceType type,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty || !await catalog.ExistsAsync(id, type, cancellationToken))
        {
            throw new TrackingContentNotFoundException();
        }
    }

    public Task<IReadOnlyList<CatalogSeasonSummary>?> GetSeasonsAsync(
        Guid seriesId,
        CatalogProvider provider,
        CancellationToken cancellationToken) =>
        seasons.GetSeasonsAsync(seriesId, provider, cancellationToken);

    /// <summary>The season of a series known to the catalog; 404 when it cannot be read.</summary>
    public async Task<CatalogSeason> GetSeasonAsync(
        Guid seriesId,
        int seasonNumber,
        CatalogProvider provider,
        CancellationToken cancellationToken)
    {
        if (seasonNumber < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(seasonNumber),
                "O número da temporada não pode ser negativo.");
        }

        await RequireAsync(seriesId, CatalogReferenceType.Series, cancellationToken);
        var season = await seasons.GetSeasonAsync(seriesId, seasonNumber, provider, cancellationToken);
        if (season is null || season.SeriesId != seriesId)
        {
            throw new TrackingContentNotFoundException();
        }

        return season;
    }
}
