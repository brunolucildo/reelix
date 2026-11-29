using System.Net;

namespace Reelix.UnitTests.Characterization;

/// <summary>
/// Batch 0 of spec 0016 for the nine Ratings and Comments routes: ratings, comment visibility,
/// spoiler masking, author name and avatar for the owner and for third parties, enum inputs in
/// any case and as integers, the 400/404 problems and the <c>reviews-write</c> rate limit.
/// Recorded on the code before the refactoring (golden files in <c>Golden/0016</c>).
/// </summary>
[Trait("Category", "Integration")]
[Collection(PostgresCharacterizationCollection.Name)]
public sealed class RatingsHttpCharacterizationTests(PostgresCharacterizationFixture fixture)
    : Spec0016CharacterizationBase(fixture)
{
    [Fact]
    public async Task Ratings_KeepTheirContract()
    {
        var movie = await SeedTitleAsync("960001", "movie", "movie");
        var series = await SeedTitleAsync("960002", "series", "series");
        var episode = await SeedEpisodeAsync("960003", series, "episode");
        var otherSeries = await SeedTitleAsync("960004", "series", "other-series");
        var ana = await AccountAsync("ana", new { displayName = "Ana", profileIsPublic = true, favoritesArePublic = false, watchHistoryIsPublic = false });
        var bruno = await AccountAsync("bruno");
        var stranger = Name(Guid.NewGuid(), "stranger-subject");

        Golden("ratings-mine-without-account", await GetAsync(stranger, "/api/v1/ratings/mine"));
        Golden("ratings-mine-invalid-page", await GetAsync(stranger, "/api/v1/ratings/mine?page=0"));
        Golden("ratings-mine-invalid-page-size", await GetAsync(stranger, "/api/v1/ratings/mine?pageSize=51"));
        Golden("ratings-summary-without-account", await GetAsync(stranger, $"/api/v1/ratings/movie/{movie}"));
        Golden("ratings-summary-invalid-type", await GetAsync(ana.Subject, $"/api/v1/ratings/book/{movie}"));
        Golden("ratings-summary-unknown-target", await GetAsync(ana.Subject, $"/api/v1/ratings/movie/{Guid.NewGuid()}"));
        Golden("ratings-summary-wrong-type", await GetAsync(ana.Subject, $"/api/v1/ratings/series/{movie}"));
        Golden("ratings-summary-empty-target", await GetAsync(ana.Subject, $"/api/v1/ratings/movie/{Guid.Empty}"));
        Golden("ratings-summary-episode-without-series", await GetAsync(ana.Subject, $"/api/v1/ratings/episode/{episode}"));
        Golden("ratings-summary-episode-wrong-series", await GetAsync(ana.Subject, $"/api/v1/ratings/episode/{episode}?seriesId={otherSeries}"));
        Golden("ratings-summary-movie-with-series", await GetAsync(ana.Subject, $"/api/v1/ratings/movie/{movie}?seriesId={series}"));

        var anaRating = await SendJsonAsync(HttpMethod.Put, ana.Subject, $"/api/v1/ratings/movie/{movie}", """{"score":4.5,"audience":"public"}""");
        Name(anaRating.Json().GetProperty("myRating").GetProperty("id").GetGuid(), "ana-movie-rating");
        Golden("ratings-put-public-lowercase", anaRating);
        Clock.Advance(TimeSpan.FromMinutes(1));
        Golden("ratings-put-update-uppercase", await SendJsonAsync(HttpMethod.Put, ana.Subject, $"/api/v1/ratings/MOVIE/{movie}", """{"score":3,"audience":"PUBLIC"}"""));
        var brunoRating = await SendJsonAsync(HttpMethod.Put, bruno.Subject, $"/api/v1/ratings/movie/{movie}", """{"score":5,"audience":1}""");
        Name(brunoRating.Json().GetProperty("myRating").GetProperty("id").GetGuid(), "bruno-movie-rating");
        Golden("ratings-put-integer-audience", brunoRating);
        Golden("ratings-put-invalid-score", await SendJsonAsync(HttpMethod.Put, bruno.Subject, $"/api/v1/ratings/movie/{movie}", """{"score":7,"audience":"public"}"""));
        Golden("ratings-put-invalid-audience", await SendJsonAsync(HttpMethod.Put, bruno.Subject, $"/api/v1/ratings/movie/{movie}", """{"score":2,"audience":"friends"}"""));
        Golden("ratings-put-invalid-type", await SendJsonAsync(HttpMethod.Put, bruno.Subject, $"/api/v1/ratings/book/{movie}", """{"score":2,"audience":"public"}"""));
        Golden("ratings-put-unknown-target", await SendJsonAsync(HttpMethod.Put, bruno.Subject, $"/api/v1/ratings/movie/{Guid.NewGuid()}", """{"score":2,"audience":"public"}"""));
        Golden("ratings-put-episode-not-tracked", await SendJsonAsync(HttpMethod.Put, ana.Subject, $"/api/v1/ratings/episode/{episode}", $$"""{"score":4,"audience":"private","seriesId":"{{series}}"}"""));

        var tracked = await PutAsync(ana.Subject, $"/api/v1/tracking/series/{series}/episodes/{episode}", new { watchedAt = (DateTimeOffset?)null });
        Clock.Advance(TimeSpan.FromMinutes(1));
        var episodeRating = await SendJsonAsync(HttpMethod.Put, ana.Subject, $"/api/v1/ratings/episode/{episode}", $$"""{"score":4,"audience":"private","seriesId":"{{series}}"}""");
        if (episodeRating.Status == HttpStatusCode.OK)
        {
            Name(episodeRating.Json().GetProperty("myRating").GetProperty("id").GetGuid(), "ana-episode-rating");
        }

        Golden("ratings-track-episode-status", tracked with { Body = string.Empty });
        Golden("ratings-put-episode-private", episodeRating);
        Golden("ratings-summary-as-bruno", await GetAsync(bruno.Subject, $"/api/v1/ratings/movie/{movie}"));
        Golden("ratings-summary-episode-as-ana", await GetAsync(ana.Subject, $"/api/v1/ratings/episode/{episode}?seriesId={series}"));
        Golden("ratings-mine-ana", await GetAsync(ana.Subject, "/api/v1/ratings/mine"));
        Golden("ratings-mine-ana-page-2", await GetAsync(ana.Subject, "/api/v1/ratings/mine?page=2&pageSize=1"));

        Golden("ratings-delete-invalid-type", await DeleteAsync(bruno.Subject, $"/api/v1/ratings/book/{movie}"));
        Golden("ratings-delete-missing", await DeleteAsync(bruno.Subject, $"/api/v1/ratings/series/{series}"));
        Golden("ratings-delete", await DeleteAsync(bruno.Subject, $"/api/v1/ratings/movie/{movie}"));
        Golden("ratings-summary-after-delete", await GetAsync(bruno.Subject, $"/api/v1/ratings/movie/{movie}"));
    }

    [Fact]
    public async Task DeleteRating_WithAnEmptyTarget_LetsTheArgumentErrorEscape()
    {
        var subject = Guid.NewGuid();

        var result = await DeleteAsync(subject, $"/api/v1/ratings/movie/{Guid.Empty}");

        Assert.Equal(HttpStatusCode.InternalServerError, result.Status);
    }

    [Fact]
    public async Task Comments_KeepTheirContract()
    {
        var movie = await SeedTitleAsync("961001", "movie", "movie");
        var series = await SeedTitleAsync("961002", "series", "series");
        var episode = await SeedEpisodeAsync("961003", series, "episode");
        var ana = await AccountAsync("ana", new { displayName = "Ana", profileIsPublic = true, favoritesArePublic = false, watchHistoryIsPublic = false, avatarKey = "noir" });
        var carla = await AccountAsync("carla", new { displayName = "Carla", profileIsPublic = false, favoritesArePublic = false, watchHistoryIsPublic = false, avatarKey = "cosmic" });
        var dani = await AccountAsync("dani");
        var eva = await AccountAsync("eva");
        var stranger = Name(Guid.NewGuid(), "stranger-subject");

        var anaPublic = await SendJsonAsync(HttpMethod.Post, ana.Subject, $"/api/v1/comments/movie/{movie}", """{"content":"  Gostei muito.  ","containsSpoiler":false,"audience":"public","requestAutomatedAnalysis":false}""");
        NameFrom(anaPublic, "id", "ana-public");
        Golden("comments-create-public", anaPublic);
        Clock.Advance(TimeSpan.FromMinutes(1));
        var anaSpoiler = await SendJsonAsync(HttpMethod.Post, ana.Subject, $"/api/v1/comments/movie/{movie}", """{"content":"O final surpreende.","containsSpoiler":true,"audience":"PUBLIC","requestAutomatedAnalysis":true}""");
        NameFrom(anaSpoiler, "id", "ana-spoiler");
        Golden("comments-create-spoiler-automated", anaSpoiler);
        Clock.Advance(TimeSpan.FromMinutes(1));
        var anaPrivate = await SendJsonAsync(HttpMethod.Post, ana.Subject, $"/api/v1/comments/movie/{movie}", """{"content":"Nota para mim.","containsSpoiler":false,"audience":0,"requestAutomatedAnalysis":false}""");
        NameFrom(anaPrivate, "id", "ana-private");
        Golden("comments-create-private-integer", anaPrivate);
        Clock.Advance(TimeSpan.FromMinutes(1));
        var carlaPublic = await PostAsync(carla.Subject, $"/api/v1/comments/movie/{movie}", new { content = "Comentário da Carla.", containsSpoiler = false, audience = "public", requestAutomatedAnalysis = false });
        NameFrom(carlaPublic, "id", "carla-public");
        Golden("comments-create-private-profile", carlaPublic);
        Clock.Advance(TimeSpan.FromMinutes(1));
        var daniPublic = await PostAsync(dani.Subject, $"/api/v1/comments/movie/{movie}", new { content = "Sem perfil.", containsSpoiler = false, audience = "public", requestAutomatedAnalysis = false });
        NameFrom(daniPublic, "id", "dani-public");
        Golden("comments-create-without-profile", daniPublic);

        Golden("comments-create-empty", await PostAsync(eva.Subject, $"/api/v1/comments/movie/{movie}", new { content = "   ", containsSpoiler = false, audience = "public", requestAutomatedAnalysis = false }));
        Golden("comments-create-too-long", await PostAsync(eva.Subject, $"/api/v1/comments/movie/{movie}", new { content = new string('a', 2001), containsSpoiler = false, audience = "public", requestAutomatedAnalysis = false }));
        Golden("comments-create-invalid-type", await PostAsync(eva.Subject, $"/api/v1/comments/book/{movie}", new { content = "Oi", containsSpoiler = false, audience = "public", requestAutomatedAnalysis = false }));
        Golden("comments-create-unknown-target", await PostAsync(eva.Subject, $"/api/v1/comments/movie/{Guid.NewGuid()}", new { content = "Oi", containsSpoiler = false, audience = "public", requestAutomatedAnalysis = false }));
        Golden("comments-create-episode-without-series", await PostAsync(eva.Subject, $"/api/v1/comments/episode/{episode}", new { content = "Oi", containsSpoiler = false, audience = "public", requestAutomatedAnalysis = false }));
        var episodeComment = await PostAsync(ana.Subject, $"/api/v1/comments/episode/{episode}", new { content = "Episódio ótimo.", containsSpoiler = false, audience = "public", requestAutomatedAnalysis = false, seriesId = series });
        NameFrom(episodeComment, "id", "ana-episode");
        Golden("comments-create-episode", episodeComment);

        Golden("comments-list-as-ana", await GetAsync(ana.Subject, $"/api/v1/comments/movie/{movie}"));
        Golden("comments-list-as-carla", await GetAsync(carla.Subject, $"/api/v1/comments/movie/{movie}"));
        Golden("comments-list-as-dani", await GetAsync(dani.Subject, $"/api/v1/comments/movie/{movie}"));
        Golden("comments-list-without-account", await GetAsync(stranger, $"/api/v1/comments/movie/{movie}"));
        Golden("comments-list-page-2", await GetAsync(dani.Subject, $"/api/v1/comments/movie/{movie}?page=2&pageSize=2"));
        Golden("comments-list-invalid-page", await GetAsync(dani.Subject, $"/api/v1/comments/movie/{movie}?pageSize=51"));
        Golden("comments-list-invalid-type", await GetAsync(dani.Subject, $"/api/v1/comments/book/{movie}"));
        Golden("comments-list-unknown-target", await GetAsync(dani.Subject, $"/api/v1/comments/movie/{Guid.NewGuid()}"));
        Golden("comments-list-episode", await GetAsync(dani.Subject, $"/api/v1/comments/episode/{episode}?seriesId={series}"));

        Golden("comments-reveal-spoiler-by-third-party", await PostAsync(dani.Subject, $"/api/v1/comments/{Names.First(item => item.Value == "ana-spoiler").Key}/reveal"));
        Golden("comments-reveal-private-by-third-party", await PostAsync(dani.Subject, $"/api/v1/comments/{Names.First(item => item.Value == "ana-private").Key}/reveal"));
        Golden("comments-reveal-private-by-owner", await PostAsync(ana.Subject, $"/api/v1/comments/{Names.First(item => item.Value == "ana-private").Key}/reveal"));
        Golden("comments-reveal-unknown", await PostAsync(ana.Subject, $"/api/v1/comments/{Guid.NewGuid()}/reveal"));
        Golden("comments-reveal-empty", await PostAsync(ana.Subject, $"/api/v1/comments/{Guid.Empty}/reveal"));

        var anaPublicId = Names.First(item => item.Value == "ana-public").Key;
        Clock.Advance(TimeSpan.FromMinutes(1));
        Golden("comments-update-own", await SendJsonAsync(HttpMethod.Put, ana.Subject, $"/api/v1/comments/{anaPublicId}", """{"content":"Mudei de ideia.","containsSpoiler":true,"audience":"Private","requestAutomatedAnalysis":false}"""));
        Golden("comments-update-other", await PutAsync(dani.Subject, $"/api/v1/comments/{anaPublicId}", new { content = "Invasão", containsSpoiler = false, audience = "public", requestAutomatedAnalysis = false }));
        Golden("comments-update-invalid", await PutAsync(ana.Subject, $"/api/v1/comments/{anaPublicId}", new { content = "", containsSpoiler = false, audience = "public", requestAutomatedAnalysis = false }));
        Golden("comments-update-empty-id", await PutAsync(ana.Subject, $"/api/v1/comments/{Guid.Empty}", new { content = "Oi", containsSpoiler = false, audience = "public", requestAutomatedAnalysis = false }));
        Golden("comments-list-after-update-as-dani", await GetAsync(dani.Subject, $"/api/v1/comments/movie/{movie}"));

        Golden("comments-delete-other", await DeleteAsync(dani.Subject, $"/api/v1/comments/{anaPublicId}"));
        Golden("comments-delete-own", await DeleteAsync(ana.Subject, $"/api/v1/comments/{anaPublicId}"));
        Golden("comments-delete-again", await DeleteAsync(ana.Subject, $"/api/v1/comments/{anaPublicId}"));
    }

    [Theory]
    [InlineData("PUT", "/api/v1/ratings/movie/{0}")]
    [InlineData("DELETE", "/api/v1/ratings/movie/{0}")]
    [InlineData("POST", "/api/v1/comments/movie/{1}")]
    [InlineData("PUT", "/api/v1/comments/{1}")]
    [InlineData("DELETE", "/api/v1/comments/{1}")]
    public async Task WriteRoutes_ShareTheReviewsWriteLimit(string method, string template)
    {
        var subject = Guid.NewGuid();
        var path = string.Format(template, Guid.NewGuid(), Guid.NewGuid());

        var accepted = await CountUntilRejectedAsync(() => SendAsync(
            new HttpMethod(method),
            subject,
            path,
            method == "DELETE" ? null : new { score = 3, audience = "public", content = "x", containsSpoiler = false, requestAutomatedAnalysis = false }));

        Assert.Equal(10, accepted);
    }

    [Theory]
    [InlineData("/api/v1/ratings/mine")]
    [InlineData("/api/v1/ratings/movie/{0}")]
    [InlineData("/api/v1/comments/movie/{0}")]
    public async Task ReadRoutes_AreNotRateLimited(string template)
    {
        var subject = Guid.NewGuid();
        var path = string.Format(template, Guid.NewGuid());

        Assert.Equal(30, await CountUntilRejectedAsync(() => GetAsync(subject, path)));
    }
}
