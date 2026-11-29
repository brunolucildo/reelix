using Reelix.Application.Catalog;

namespace Reelix.Application.Tracking;

/// <summary>
/// The pure rule of "what is available to watch" and of the progress numbers. It receives the
/// instant (<c>now</c>) instead of reading a clock: an episode is available when it has no release
/// date or was released until today (UTC); a season counts when its number is zero or more and it
/// has no date or was released until today; duplicates collapse by id (episodes) and by number
/// (seasons). The percentage is <c>Round(watched * 100 / available, 2)</c> and is null without an
/// inventory, so a partial inventory never reports a complete series.
/// </summary>
public static class EpisodeAvailability
{
    public static DateOnly Today(DateTimeOffset now) => DateOnly.FromDateTime(now.UtcDateTime);

    public static IReadOnlyList<CatalogSeasonSummary> ReleasedSeasons(
        IEnumerable<CatalogSeasonSummary> seasons,
        DateTimeOffset now)
    {
        var today = Today(now);
        return seasons
            .Where(season => season.SeasonNumber >= 0 &&
                (season.ReleaseDate is null || season.ReleaseDate <= today))
            .DistinctBy(season => season.SeasonNumber)
            .ToArray();
    }

    public static IReadOnlyList<CatalogEpisode> AvailableEpisodes(CatalogSeason season, DateTimeOffset now)
    {
        var today = Today(now);
        return season.Episodes
            .Where(episode => episode.ReleaseDate is null || episode.ReleaseDate.Value <= today)
            .DistinctBy(episode => episode.Id)
            .ToArray();
    }

    public static decimal? Percentage(int watched, int available) =>
        available == 0 ? null : decimal.Round(watched * 100m / available, 2);

    public static bool? IsComplete(int watched, int available) =>
        available == 0 ? null : watched == available;
}
