using Reelix.Application.Catalog;
using Reelix.Application.Tracking;
using Reelix.UnitTests.Common;

namespace Reelix.UnitTests.Tracking;

/// <summary>The pure availability and progress rule of spec 0015 (R9), with a fixed instant.</summary>
public sealed class EpisodeAvailabilityTests
{
    private static readonly DateTimeOffset Now = FixedTimeProvider.DefaultNow;
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

    [Fact]
    public void AnEpisodeOfToday_IsAvailable_OneOfTomorrowIsNot_AndOneWithoutDateIs()
    {
        var today = Episode(Today);
        var tomorrow = Episode(Today.AddDays(1));
        var undated = Episode(null);

        var available = EpisodeAvailability.AvailableEpisodes(Season(0, today, tomorrow, undated), Now);

        Assert.Equal([today.Id, undated.Id], available.Select(episode => episode.Id));
    }

    [Fact]
    public void TodayIsTheUtcDate_EvenWhenTheInstantCarriesAnotherOffset()
    {
        var lateInSaoPaulo = new DateTimeOffset(2030, 6, 15, 22, 0, 0, TimeSpan.FromHours(-3));
        var releasedOnTheUtcDay = Episode(new DateOnly(2030, 6, 16));

        var available = EpisodeAvailability.AvailableEpisodes(Season(1, releasedOnTheUtcDay), lateInSaoPaulo);

        Assert.Single(available);
    }

    [Fact]
    public void RepeatedEpisodes_CollapseById()
    {
        var episode = Episode(null);

        var available = EpisodeAvailability.AvailableEpisodes(Season(1, episode, episode), Now);

        Assert.Single(available);
    }

    [Fact]
    public void Seasons_ExcludeNegativeAndFutureOnes_AndCollapseByNumber()
    {
        var seasons = new[]
        {
            new CatalogSeasonSummary(-1, "Inválida", null),
            new CatalogSeasonSummary(0, "Especiais", null),
            new CatalogSeasonSummary(1, "Primeira", Today),
            new CatalogSeasonSummary(1, "Primeira (repetida)", null),
            new CatalogSeasonSummary(2, "Futura", Today.AddDays(1)),
        };

        var released = EpisodeAvailability.ReleasedSeasons(seasons, Now);

        Assert.Equal([0, 1], released.Select(season => season.SeasonNumber));
        Assert.Equal("Primeira", released[1].Title);
    }

    [Theory]
    [InlineData(1, 3, 33.33)]
    [InlineData(2, 3, 66.67)]
    [InlineData(3, 3, 100)]
    [InlineData(0, 7, 0)]
    public void Percentage_IsRoundedToTwoDecimals(int watched, int available, double expected)
    {
        Assert.Equal((decimal)expected, EpisodeAvailability.Percentage(watched, available));
        Assert.Equal(watched == available, EpisodeAvailability.IsComplete(watched, available));
    }

    [Fact]
    public void WithoutAnInventory_PercentageAndCompletionAreNull()
    {
        Assert.Null(EpisodeAvailability.Percentage(0, 0));
        Assert.Null(EpisodeAvailability.IsComplete(0, 0));
    }

    private static CatalogEpisode Episode(DateOnly? releaseDate) =>
        new(Guid.NewGuid(), Guid.NewGuid().ToString("N"), 1, "Episódio", null, releaseDate, null);

    private static CatalogSeason Season(int number, params CatalogEpisode[] episodes) =>
        new(Guid.NewGuid(), Guid.NewGuid(), CatalogProvider.Tmdb, "1", "Temporada", number, null, episodes);
}
