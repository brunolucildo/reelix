using System.Net;
using Reelix.Domain.Catalog;

namespace Reelix.UnitTests.Characterization;

/// <summary>
/// Batch 0 of spec 0015 for the ten Tracking routes, over HTTP and PostgreSQL, with the real TMDB
/// adapter over a fake API for the progress routes. Recorded on the code before the refactoring
/// (golden files in <c>Golden/0015</c>), including the reads of a subject without an account.
/// </summary>
[Trait("Category", "Integration")]
[Collection(PostgresCharacterizationCollection.Name)]
public sealed class TrackingHttpCharacterizationTests(PostgresCharacterizationFixture fixture)
    : CharacterizationTestBase(fixture)
{
    private const string Tmdb = "api.themoviedb.org/";

    [Fact]
    public async Task HistoryMarkRemoveAndStatus_KeepTheirContract()
    {
        Fixture.Catalog.Reset();
        var movie = await SeedReferenceAsync("930001", "movie");
        var series = await SeedReferenceAsync("930002", "series");
        var episode = await SeedReferenceAsync("930003", "episode");
        var otherSeries = await SeedReferenceAsync("930004", "series");
        await SeedReferenceAsync("930002:2", "season");
        await SeedReferenceAsync("930002:1", "season");
        await SeedReferenceAsync("930002:-1", "season");
        await SeedReferenceAsync("930002:x", "season");
        var subject = Guid.NewGuid();
        var ids = new Dictionary<Guid, string>
        {
            [movie] = "movie",
            [series] = "series",
            [episode] = "episode",
            [otherSeries] = "otherSeries",
            [subject] = "subject",
        };

        Golden("tracking-history-without-account", await GetAsync(subject, "/api/v1/tracking/history"), ids);
        Golden("tracking-series-without-account", await GetAsync(subject, "/api/v1/tracking/series"), ids);
        Golden(
            "tracking-movie-status-without-account",
            await GetAsync(subject, $"/api/v1/tracking/movies/{movie}"),
            ids);

        var markedMovie = await PutAsync(
            subject,
            $"/api/v1/tracking/movies/{movie}",
            new { watchedAt = "2030-06-01T09:00:00-03:00" });
        AddRecordId(ids, markedMovie, "movieRecord");
        Golden("tracking-mark-movie", markedMovie, ids);
        var markedEpisode = await PutAsync(
            subject,
            $"/api/v1/tracking/series/{series}/episodes/{episode}",
            new { watchedAt = "2030-06-02T10:00:00Z" });
        AddRecordId(ids, markedEpisode, "episodeRecord");
        Golden("tracking-mark-episode", markedEpisode, ids);
        Golden(
            "tracking-mark-movie-correction",
            await PutAsync(subject, $"/api/v1/tracking/movies/{movie}", new { watchedAt = "2030-06-03T10:00:00Z" }),
            ids);
        Golden(
            "tracking-mark-movie-without-date",
            await PutAsync(subject, $"/api/v1/tracking/movies/{movie}", new { }),
            ids);
        Golden(
            "tracking-mark-movie-future",
            await PutAsync(subject, $"/api/v1/tracking/movies/{movie}", new { watchedAt = "2031-01-01T00:00:00Z" }),
            ids);
        Golden(
            "tracking-mark-movie-unknown",
            await PutAsync(subject, $"/api/v1/tracking/movies/{Guid.Empty}", new { }),
            ids);
        Golden(
            "tracking-mark-movie-wrong-type",
            await PutAsync(subject, $"/api/v1/tracking/movies/{series}", new { }),
            ids);
        Golden(
            "tracking-mark-episode-mismatch",
            await PutAsync(subject, $"/api/v1/tracking/series/{otherSeries}/episodes/{episode}", new { }),
            ids);
        Golden(
            "tracking-mark-episode-unknown-series",
            await PutAsync(subject, $"/api/v1/tracking/series/{movie}/episodes/{episode}", new { }),
            ids);

        Golden("tracking-history", await GetAsync(subject, "/api/v1/tracking/history"), ids);
        Golden(
            "tracking-history-oldest-movies",
            await GetAsync(subject, "/api/v1/tracking/history?sort=OLDEST&type=Movie&page=1&pageSize=1"),
            ids);
        Golden("tracking-history-episodes", await GetAsync(subject, "/api/v1/tracking/history?type=episode"), ids);
        Golden("tracking-history-invalid-type", await GetAsync(subject, "/api/v1/tracking/history?type=anime"), ids);
        Golden("tracking-history-invalid-sort", await GetAsync(subject, "/api/v1/tracking/history?sort=random"), ids);
        Golden("tracking-history-invalid-page", await GetAsync(subject, "/api/v1/tracking/history?pageSize=0"), ids);
        Golden("tracking-series", await GetAsync(subject, "/api/v1/tracking/series"), ids);
        Golden("tracking-series-invalid-page", await GetAsync(subject, "/api/v1/tracking/series?page=0"), ids);
        Golden("tracking-movie-status", await GetAsync(subject, $"/api/v1/tracking/movies/{movie}"), ids);
        Golden(
            "tracking-movie-status-unknown",
            await GetAsync(subject, $"/api/v1/tracking/movies/{Guid.NewGuid()}"),
            ids);

        Golden(
            "tracking-remove-episode-wrong-series",
            await CallAsync(HttpMethod.Delete, $"/api/v1/tracking/series/{otherSeries}/episodes/{episode}", subject),
            ids);
        Golden(
            "tracking-remove-episode",
            await CallAsync(HttpMethod.Delete, $"/api/v1/tracking/series/{series}/episodes/{episode}", subject),
            ids);
        Golden(
            "tracking-remove-movie",
            await CallAsync(HttpMethod.Delete, $"/api/v1/tracking/movies/{movie}", subject),
            ids);
        Golden(
            "tracking-remove-movie-again",
            await CallAsync(HttpMethod.Delete, $"/api/v1/tracking/movies/{movie}", subject),
            ids);
        Golden("tracking-movie-status-after-remove", await GetAsync(subject, $"/api/v1/tracking/movies/{movie}"), ids);
        Golden("tracking-history-after-remove", await GetAsync(subject, "/api/v1/tracking/history"), ids);
    }

    [Fact]
    public async Task RemovingWithoutAnAccount_StillAnswersNoContent()
    {
        var movie = await SeedReferenceAsync("930101", "movie");
        var subject = Guid.NewGuid();

        var removed = await CallAsync(HttpMethod.Delete, $"/api/v1/tracking/movies/{movie}", subject);

        Assert.Equal(HttpStatusCode.NoContent, removed.Status);
    }

    [Fact]
    public async Task EightConcurrentMarks_OfTheSameMovie_AllSucceedWithOneRecord()
    {
        var movie = await SeedReferenceAsync("930201", "movie");
        var subject = Guid.NewGuid();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            PutAsync(subject, $"/api/v1/tracking/movies/{movie}", new { watchedAt = "2030-06-01T00:00:00Z" })));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.Status));
        Assert.Equal(1, await Fixture.CountAsync("user_accounts", "supabase_user_id", subject));
        Assert.Equal(1, await Fixture.CountAsync("tracking_records", "target_id", movie));
    }

    [Fact]
    public async Task Progress_FollowsTheAvailabilityRule_AndKeepsItsContract()
    {
        Fixture.Catalog.Reset();
        RegisterSeries920001();
        var reader = Guid.NewGuid();
        var season = await GetAsync(reader, "/api/v1/catalog/tmdb/series/920001/seasons/1");
        Assert.Equal(HttpStatusCode.OK, season.Status);
        var seasonJson = season.Json();
        var series = seasonJson.GetProperty("seriesId").GetGuid();
        var seasonId = seasonJson.GetProperty("id").GetGuid();
        var episodes = seasonJson.GetProperty("episodes").EnumerateArray()
            .Select(item => item.GetProperty("id").GetGuid())
            .ToArray();
        var subject = Guid.NewGuid();
        var ids = new Dictionary<Guid, string>
        {
            [series] = "series",
            [seasonId] = "season1",
            [episodes[0]] = "today",
            [episodes[1]] = "tomorrow",
            [episodes[2]] = "old",
            [subject] = "subject",
        };
        var path = $"/api/v1/tracking/series/{series}";

        Fixture.Catalog.Reset();
        RegisterSeries920001();
        Golden("tracking-progress-without-account", await GetAsync(subject, $"{path}/progress"), ids, Fixture.Catalog.Requests);
        Golden(
            "tracking-season-progress-without-account",
            await GetAsync(subject, $"{path}/seasons/1/progress"),
            ids);
        Golden(
            "tracking-pending-without-account",
            await GetAsync(subject, $"{path}/seasons/1/episodes/pending"),
            ids);

        await PutAsync(subject, $"{path}/episodes/{episodes[0]}", new { watchedAt = "2030-06-15T08:00:00Z" });
        await PutAsync(subject, $"{path}/episodes/{episodes[1]}", new { watchedAt = "2030-06-15T08:00:00Z" });
        Golden("tracking-progress", await GetAsync(subject, $"{path}/progress?provider=TMDB"), ids);
        Golden("tracking-season-progress", await GetAsync(subject, $"{path}/seasons/1/progress"), ids);
        Golden("tracking-pending", await GetAsync(subject, $"{path}/seasons/1/episodes/pending"), ids);
        Golden("tracking-progress-omdb", await GetAsync(subject, $"{path}/progress?provider=omdb"), ids);
        Golden("tracking-season-progress-omdb", await GetAsync(subject, $"{path}/seasons/1/progress?provider=omdb"), ids);
        Golden("tracking-progress-invalid-provider", await GetAsync(subject, $"{path}/progress?provider=zzz"), ids);
        Golden("tracking-season-progress-negative", await GetAsync(subject, $"{path}/seasons/-1/progress"), ids);
        Golden("tracking-pending-negative", await GetAsync(subject, $"{path}/seasons/-1/episodes/pending"), ids);
        Golden("tracking-season-progress-not-found", await GetAsync(subject, $"{path}/seasons/7/progress"), ids);
        Golden("tracking-season-progress-provider-error", await GetAsync(subject, $"{path}/seasons/3/progress"), ids);
        var unknown = $"/api/v1/tracking/series/{Guid.NewGuid()}";
        Golden("tracking-progress-unknown-series", await GetAsync(subject, $"{unknown}/progress"), ids);
        Golden("tracking-season-progress-unknown-series", await GetAsync(subject, $"{unknown}/seasons/1/progress"), ids);
        Golden("tracking-pending-unknown-series", await GetAsync(subject, $"{unknown}/seasons/1/episodes/pending"), ids);
        Golden("tracking-pending-invalid-provider", await GetAsync(subject, $"{path}/seasons/1/episodes/pending?provider=x"), ids);
    }

    private void RegisterSeries920001()
    {
        Fixture.Catalog.OnJson(
            Tmdb + "3/tv/920001/season/0",
            """{"name":"Especiais","season_number":0,"episodes":[{"id":9200001,"episode_number":1,"name":"Especial","air_date":null}]}""");
        Fixture.Catalog.OnJson(
            Tmdb + "3/tv/920001/season/1",
            """
            {"name":"Temporada 1","season_number":1,"air_date":"2030-01-01","episodes":[
              {"id":9200011,"episode_number":1,"name":"Hoje","air_date":"2030-06-15"},
              {"id":9200012,"episode_number":2,"name":"Amanhã","air_date":"2030-06-16"},
              {"id":9200013,"episode_number":3,"name":"Antigo","air_date":"2030-01-01"},
              {"id":9200011,"episode_number":1,"name":"Hoje (repetido)","air_date":"2030-06-15"}
            ]}
            """);
        Fixture.Catalog.On(Tmdb + "3/tv/920001/season/3", _ => FakeCatalogHttp.Json("{}", HttpStatusCode.InternalServerError));
        Fixture.Catalog.OnJson(Tmdb + "3/tv/920001/season/7", "{}", HttpStatusCode.NotFound);
        Fixture.Catalog.OnJson(
            Tmdb + "3/tv/920001",
            """
            {"id":920001,"name":"Série","seasons":[
              {"season_number":1,"name":"Temporada 1","air_date":"2030-01-01"},
              {"season_number":0,"name":"Especiais"},
              {"season_number":2,"name":"Temporada 2","air_date":"2030-12-01"},
              {"season_number":-3,"name":"Negativa"}
            ]}
            """);
    }

    private async Task<Guid> SeedReferenceAsync(string externalId, string contentType)
    {
        await using var dbContext = Fixture.CreateDbContext();
        var reference = ExternalCatalogReference.Create("tmdb", externalId, contentType, Clock.GetUtcNow());
        dbContext.ExternalCatalogReferences.Add(reference);
        await dbContext.SaveChangesAsync();
        return reference.Id;
    }

    private static void AddRecordId(Dictionary<Guid, string> ids, ApiResult result, string name)
    {
        if (result.Status == HttpStatusCode.OK)
        {
            ids[result.Json().GetProperty("id").GetGuid()] = name;
        }
    }

    private static void Golden(
        string name,
        ApiResult result,
        IReadOnlyDictionary<Guid, string> ids,
        IReadOnlyList<string>? providerCalls = null) =>
        GoldenResponse.AssertMatches(name, result, ids, providerCalls);
}
