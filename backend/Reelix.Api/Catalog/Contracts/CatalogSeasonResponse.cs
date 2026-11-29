using Reelix.Application.Catalog;

namespace Reelix.Api.Catalog.Contracts;

/// <summary>HTTP contract of an episode of a season.</summary>
public sealed record CatalogEpisodeResponse(
    Guid Id,
    string ExternalId,
    int? EpisodeNumber,
    string Title,
    string? Overview,
    DateOnly? ReleaseDate,
    int? RuntimeMinutes,
    string? StillUrl)
{
    public static CatalogEpisodeResponse From(CatalogEpisode episode) =>
        new(
            episode.Id,
            episode.ExternalId,
            episode.EpisodeNumber,
            episode.Title,
            episode.Overview,
            episode.ReleaseDate,
            episode.RuntimeMinutes,
            episode.StillUrl);
}

/// <summary>HTTP contract of <c>GET /api/v1/catalog/{provider}/series/{externalSeriesId}/seasons/{seasonNumber}</c>.</summary>
public sealed record CatalogSeasonResponse(
    Guid Id,
    Guid SeriesId,
    CatalogProvider Provider,
    string ExternalSeriesId,
    string? Title,
    int SeasonNumber,
    DateOnly? ReleaseDate,
    IReadOnlyList<CatalogEpisodeResponse> Episodes)
{
    public static CatalogSeasonResponse From(CatalogSeason season) =>
        new(
            season.Id,
            season.SeriesId,
            season.Provider,
            season.ExternalSeriesId,
            season.Title,
            season.SeasonNumber,
            season.ReleaseDate,
            season.Episodes.Select(CatalogEpisodeResponse.From).ToArray());
}

/// <summary>HTTP contract of one season of <c>GET /api/v1/catalog/{provider}/series/{externalSeriesId}/seasons</c>.</summary>
public sealed record CatalogSeasonSummaryResponse(
    int SeasonNumber,
    string? Title,
    DateOnly? ReleaseDate)
{
    public static IReadOnlyList<CatalogSeasonSummaryResponse> From(IReadOnlyList<CatalogSeasonSummary> seasons) =>
        seasons.Select(season => new CatalogSeasonSummaryResponse(
            season.SeasonNumber,
            season.Title,
            season.ReleaseDate)).ToArray();
}
