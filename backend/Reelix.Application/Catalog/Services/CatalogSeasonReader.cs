namespace Reelix.Application.Catalog;

/// <summary>
/// Capability shared by the season routes of the Catalog and by <see cref="ICatalogSeriesSeasons"/>:
/// reads a season or the season list of a series from the provider, by external id, and
/// registers what it read.
/// </summary>
public sealed class CatalogSeasonReader(
    CatalogProviders providers,
    CatalogReferenceService references)
{
    public async Task<CatalogSeason?> GetSeasonAsync(
        CatalogProvider provider,
        string externalSeriesId,
        int seasonNumber,
        string language,
        CancellationToken cancellationToken)
    {
        CatalogRules.ValidateExternalId(externalSeriesId);
        CatalogRules.ValidateLanguage(language);
        CatalogRules.ValidateSeasonNumber(seasonNumber);

        var externalId = externalSeriesId.Trim();
        var season = await providers.Get(provider).GetSeasonAsync(
            externalId,
            seasonNumber,
            language,
            cancellationToken);
        return season is null
            ? null
            : await references.RegisterSeasonAsync(provider, externalId, season, cancellationToken);
    }

    public async Task<IReadOnlyList<CatalogSeasonSummary>?> GetSeasonsAsync(
        CatalogProvider provider,
        string externalSeriesId,
        string language,
        CancellationToken cancellationToken)
    {
        CatalogRules.ValidateExternalId(externalSeriesId);
        CatalogRules.ValidateLanguage(language);
        var seasons = await providers.Get(provider).GetSeasonsAsync(
            externalSeriesId.Trim(),
            language,
            cancellationToken);
        return seasons?.Select(season => new CatalogSeasonSummary(
            season.SeasonNumber,
            season.Title,
            season.ReleaseDate)).ToArray();
    }
}
