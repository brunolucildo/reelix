using System.Net;

namespace Reelix.UnitTests.Characterization;

/// <summary>
/// Batch 0 of spec 0016 for the six Users routes (onboarding and profile): the reads of a subject
/// without an account, every onboarding validation and its message, the step enum in any case and
/// as an integer, the provider failure of the genre check, optional consent members kept when
/// omitted, and the public profile. Recorded on the code before the refactoring.
/// </summary>
[Trait("Category", "Integration")]
[Collection(PostgresCharacterizationCollection.Name)]
public sealed class UsersHttpCharacterizationTests(PostgresCharacterizationFixture fixture)
    : Spec0016CharacterizationBase(fixture)
{
    private const string Tmdb = "api.themoviedb.org/";
    private const string MovieGenres = """{"genres":[{"id":28,"name":"Ação"},{"id":35,"name":"Comédia"},{"id":18,"name":"Drama"}]}""";
    private const string SeriesGenres = """{"genres":[{"id":18,"name":"Drama"},{"id":10765,"name":"Sci-Fi & Fantasy"}]}""";

    [Fact]
    public async Task Onboarding_KeepsItsContract()
    {
        var movie = await SeedTitleAsync("964001", "movie", "movie");
        var otherMovie = await SeedTitleAsync("964002", "movie", "other-movie");
        var series = await SeedTitleAsync("964003", "series", "series");
        var subject = Name(Guid.NewGuid(), "subject");
        var newcomer = Name(Guid.NewGuid(), "newcomer-subject");
        Fixture.Catalog.Reset();
        Fixture.Catalog.OnJson(Tmdb + "3/genre/movie/list", MovieGenres);
        Fixture.Catalog.On(Tmdb + "3/genre/tv/list", _ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        Golden("onboarding-get-without-account", await GetAsync(newcomer, "/api/v1/onboarding"));
        Golden("onboarding-provider-failure", await PutAsync(subject, "/api/v1/onboarding/progress", Progress("genres", seriesGenreIds: [18])));

        Fixture.Catalog.Reset();
        Fixture.Catalog.OnJson(Tmdb + "3/genre/movie/list", MovieGenres);
        Fixture.Catalog.OnJson(Tmdb + "3/genre/tv/list", SeriesGenres);
        Golden("onboarding-step-completed", await PutAsync(subject, "/api/v1/onboarding/progress", Progress("completed")));
        Golden("onboarding-step-unknown", await SendJsonAsync(HttpMethod.Put, subject, "/api/v1/onboarding/progress", """{"currentStep":"banana","movieGenreIds":[],"seriesGenreIds":[],"favoriteMovieIds":[],"favoriteSeriesIds":[]}"""));
        Golden("onboarding-step-out-of-range", await SendJsonAsync(HttpMethod.Put, subject, "/api/v1/onboarding/progress", """{"currentStep":42,"movieGenreIds":[],"seriesGenreIds":[],"favoriteMovieIds":[],"favoriteSeriesIds":[]}"""));
        Golden("onboarding-too-many-genres", await PutAsync(subject, "/api/v1/onboarding/progress", Progress("genres", movieGenreIds: Enumerable.Range(1, 21).ToArray())));
        Golden("onboarding-repeated-genres", await PutAsync(subject, "/api/v1/onboarding/progress", Progress("genres", seriesGenreIds: [18, 18])));
        Golden("onboarding-too-many-favorites", await PutAsync(subject, "/api/v1/onboarding/progress", Progress("favoriteMovies", favoriteMovieIds: Enumerable.Range(0, 11).Select(_ => Guid.NewGuid()).ToArray())));
        Golden("onboarding-repeated-series", await PutAsync(subject, "/api/v1/onboarding/progress", Progress("favoriteSeries", favoriteSeriesIds: [series, series])));
        Golden("onboarding-missing-list", await SendJsonAsync(HttpMethod.Put, subject, "/api/v1/onboarding/progress", """{"currentStep":"genres","movieGenreIds":[],"seriesGenreIds":[],"favoriteMovieIds":[]}"""));
        Golden("onboarding-unknown-movie-genre", await PutAsync(subject, "/api/v1/onboarding/progress", Progress("genres", movieGenreIds: [28, 99])));
        Golden("onboarding-unknown-series-genre", await PutAsync(subject, "/api/v1/onboarding/progress", Progress("genres", seriesGenreIds: [28])));
        Golden("onboarding-unknown-favorite-movie", await PutAsync(subject, "/api/v1/onboarding/progress", Progress("favoriteMovies", favoriteMovieIds: [movie, Guid.NewGuid()])));
        Golden("onboarding-series-as-movie", await PutAsync(subject, "/api/v1/onboarding/progress", Progress("favoriteMovies", favoriteMovieIds: [series])));
        Golden("onboarding-movie-as-series", await PutAsync(subject, "/api/v1/onboarding/progress", Progress("favoriteSeries", favoriteSeriesIds: [movie])));

        Golden("onboarding-save-lowercase-step", await PutAsync(subject, "/api/v1/onboarding/progress", Progress("genres", movieGenreIds: [35, 28], seriesGenreIds: [10765, 18])));
        Golden("onboarding-save-pascal-step", await SendJsonAsync(HttpMethod.Put, subject, "/api/v1/onboarding/progress", $$"""{"currentStep":"FavoriteMovies","movieGenreIds":[18],"seriesGenreIds":[],"favoriteMovieIds":["{{otherMovie}}","{{movie}}"],"favoriteSeriesIds":["{{series}}"]}"""));
        Golden("onboarding-save-integer-step", await SendJsonAsync(HttpMethod.Put, subject, "/api/v1/onboarding/progress", """{"currentStep":4,"movieGenreIds":[18],"seriesGenreIds":[],"favoriteMovieIds":[],"favoriteSeriesIds":[]}"""));
        Golden("onboarding-get-after-save", await GetAsync(subject, "/api/v1/onboarding"));
        Clock.Advance(TimeSpan.FromMinutes(1));
        Golden("onboarding-complete", await PostAsync(subject, "/api/v1/onboarding/complete"));
        Golden("onboarding-complete-again", await PostAsync(subject, "/api/v1/onboarding/complete"));
        Golden("onboarding-complete-without-account", await PostAsync(Name(Guid.NewGuid(), "late-subject"), "/api/v1/onboarding/complete"));
        Golden("onboarding-save-after-complete", await PutAsync(subject, "/api/v1/onboarding/progress", Progress("review", movieGenreIds: [28])));
    }

    [Fact]
    public async Task Profile_KeepsItsContract()
    {
        var movie = await SeedTitleAsync("965001", "movie", "movie");
        var series = await SeedTitleAsync("965002", "series", "series");
        var ana = Name(Guid.NewGuid(), "ana-subject");
        var newcomer = Name(Guid.NewGuid(), "newcomer-subject");

        Golden("profile-get-without-account", await GetAsync(newcomer, "/api/v1/profile"));
        var created = await PutAsync(ana, "/api/v1/profile", new
        {
            displayName = "  Ana Souza  ",
            biography = "  Cinéfila.  ",
            profileIsPublic = true,
            favoritesArePublic = true,
            watchHistoryIsPublic = false,
            isDiscoverable = true,
            watchHistorySharedWithFriends = true,
            favoritesSharedWithFriends = false,
            ratingsSharedWithFriends = true,
            avatarKey = "robot",
        });
        Golden("profile-put-full", created);
        var anaAccount = Name((await GetAsync(ana, "/api/v1/auth/me")).Json().GetProperty("id").GetGuid(), "ana");
        Clock.Advance(TimeSpan.FromMinutes(1));
        Golden("profile-put-keeps-omitted-consents", await SendJsonAsync(HttpMethod.Put, ana, "/api/v1/profile", """{"displayName":"Ana","biography":null,"profileIsPublic":true,"favoritesArePublic":true,"watchHistoryIsPublic":true}"""));
        Golden("profile-put-initials-avatar", await SendJsonAsync(HttpMethod.Put, ana, "/api/v1/profile", """{"displayName":"Ana","profileIsPublic":true,"favoritesArePublic":true,"watchHistoryIsPublic":true,"avatarKey":"initials","isDiscoverable":false}"""));
        Golden("profile-put-name-too-long", await PutAsync(ana, "/api/v1/profile", new { displayName = new string('a', 51), profileIsPublic = true, favoritesArePublic = true, watchHistoryIsPublic = true }));
        Golden("profile-put-bio-too-long", await PutAsync(ana, "/api/v1/profile", new { displayName = "Ana", biography = new string('b', 501), profileIsPublic = true, favoritesArePublic = true, watchHistoryIsPublic = true }));
        Golden("profile-put-unknown-avatar", await PutAsync(ana, "/api/v1/profile", new { displayName = "Ana", profileIsPublic = true, favoritesArePublic = true, watchHistoryIsPublic = true, avatarKey = "dragon" }));
        Golden("profile-put-missing-flags", await SendJsonAsync(HttpMethod.Put, ana, "/api/v1/profile", """{"displayName":"Ana"}"""));
        Golden("profile-get-own", await GetAsync(ana, "/api/v1/profile"));
        await PutAsync(ana, "/api/v1/profile", new { displayName = "Ana", profileIsPublic = true, favoritesArePublic = true, watchHistoryIsPublic = true });

        Golden("profile-public-without-favorites", await GetAsync(newcomer, $"/api/v1/profile/{anaAccount}"));
        Fixture.Catalog.Reset();
        Fixture.Catalog.OnJson(Tmdb + "3/genre/movie/list", MovieGenres);
        Fixture.Catalog.OnJson(Tmdb + "3/genre/tv/list", SeriesGenres);
        Assert.Equal(HttpStatusCode.OK, (await PutAsync(ana, "/api/v1/onboarding/progress", Progress("review", favoriteMovieIds: [movie], favoriteSeriesIds: [series]))).Status);
        Golden("profile-public-with-favorites", await GetAsync(newcomer, $"/api/v1/profile/{anaAccount}"));
        await PutAsync(ana, "/api/v1/profile", new { displayName = "Ana", profileIsPublic = true, favoritesArePublic = false, watchHistoryIsPublic = true });
        Golden("profile-public-favorites-hidden", await GetAsync(newcomer, $"/api/v1/profile/{anaAccount}"));
        await PutAsync(ana, "/api/v1/profile", new { displayName = "Ana", profileIsPublic = false, favoritesArePublic = true, watchHistoryIsPublic = true });
        Golden("profile-public-private", await GetAsync(newcomer, $"/api/v1/profile/{anaAccount}"));
        Golden("profile-public-private-as-owner", await GetAsync(ana, $"/api/v1/profile/{anaAccount}"));
        Golden("profile-public-unknown", await GetAsync(ana, $"/api/v1/profile/{Guid.NewGuid()}"));
    }

    /// <summary>
    /// Spec 0016 (R7): the reads answer a new subject exactly as before the refactoring (the golden
    /// files above) but no longer create the account, preferences or profile rows.
    /// </summary>
    [Fact]
    public async Task Reads_OfANewSubject_WriteNothing()
    {
        var subject = Guid.NewGuid();

        var onboarding = await GetAsync(subject, "/api/v1/onboarding");
        var profile = await GetAsync(subject, "/api/v1/profile");

        Assert.Equal(System.Net.HttpStatusCode.OK, onboarding.Status);
        Assert.Equal(System.Net.HttpStatusCode.OK, profile.Status);
        Assert.Equal(0, await Fixture.CountAsync("user_accounts", "supabase_user_id", subject));
        await using var dbContext = Fixture.CreateDbContext();
        Assert.Equal(0, await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.CountAsync(
            dbContext.UserPreferences, item => !dbContext.UserAccounts.Any(account => account.Id == item.AccountId)));
        Assert.Equal(0, await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.CountAsync(
            dbContext.UserProfiles, item => !dbContext.UserAccounts.Any(account => account.Id == item.AccountId)));
    }

    private static object Progress(
        string step,
        int[]? movieGenreIds = null,
        int[]? seriesGenreIds = null,
        Guid[]? favoriteMovieIds = null,
        Guid[]? favoriteSeriesIds = null) =>
        new
        {
            currentStep = step,
            movieGenreIds = movieGenreIds ?? [],
            seriesGenreIds = seriesGenreIds ?? [],
            favoriteMovieIds = favoriteMovieIds ?? [],
            favoriteSeriesIds = favoriteSeriesIds ?? [],
        };
}
