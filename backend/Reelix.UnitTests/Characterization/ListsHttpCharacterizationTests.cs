using System.Net;
using Reelix.Domain.Catalog;

namespace Reelix.UnitTests.Characterization;

/// <summary>
/// Batch 0 of spec 0015 for the fifteen routes of favorites, watchlist, title status and private
/// lists, over HTTP and PostgreSQL. Recorded on the code before the refactoring (golden files in
/// <c>Golden/0015</c>), including the reads of a subject without an account.
/// </summary>
[Trait("Category", "Integration")]
[Collection(PostgresCharacterizationCollection.Name)]
public sealed class ListsHttpCharacterizationTests(PostgresCharacterizationFixture fixture)
    : CharacterizationTestBase(fixture)
{
    [Fact]
    public async Task FavoritesWatchlistAndStatus_KeepTheirContract()
    {
        var movie = await SeedReferenceAsync("940001", "movie");
        // Favorites are paged by title id; the golden page of size 1 was recorded with the series
        // first, so the series id must sort before the movie id (PostgreSQL uuid order).
        var series = await SeedReferenceSortedBeforeAsync("940002", "series", movie);
        var episode = await SeedReferenceAsync("940003", "episode");
        var subject = Guid.NewGuid();
        var ids = new Dictionary<Guid, string> { [movie] = "movie", [series] = "series", [episode] = "episode" };

        Golden("lists-favorites-without-account", await GetAsync(subject, "/api/v1/favorites"), ids);
        Golden("lists-watchlist-without-account", await GetAsync(subject, "/api/v1/watchlist"), ids);
        Golden(
            "lists-title-status-without-account",
            await PostAsync(subject, "/api/v1/title-status", new { titleIds = new[] { movie, series } }),
            ids);

        Golden("lists-add-favorite", await PutAsync(subject, $"/api/v1/favorites/{movie}", new { contentType = "movie" }), ids);
        Golden("lists-add-favorite-again", await PutAsync(subject, $"/api/v1/favorites/{movie}", new { contentType = "Movie" }), ids);
        Golden("lists-add-favorite-series", await PutAsync(subject, $"/api/v1/favorites/{series}", new { contentType = "SERIES" }), ids);
        Golden(
            "lists-add-favorite-wrong-type",
            await PutAsync(subject, $"/api/v1/favorites/{episode}", new { contentType = "series" }),
            ids);
        Golden(
            "lists-add-favorite-unknown",
            await PutAsync(subject, $"/api/v1/favorites/{Guid.NewGuid()}", new { contentType = "movie" }),
            ids);
        Golden(
            "lists-add-favorite-empty-id",
            await PutAsync(subject, $"/api/v1/favorites/{Guid.Empty}", new { contentType = "movie" }),
            ids);
        Golden("lists-favorites", await GetAsync(subject, "/api/v1/favorites?page=1&pageSize=1"), ids);
        Golden("lists-favorites-invalid-page", await GetAsync(subject, "/api/v1/favorites?pageSize=101"), ids);

        Clock.Advance(TimeSpan.FromMinutes(1));
        Golden("lists-add-watchlist", await PutAsync(subject, $"/api/v1/watchlist/{series}", new { contentType = "series" }), ids);
        Clock.Advance(TimeSpan.FromMinutes(1));
        Golden("lists-add-watchlist-movie", await PutAsync(subject, $"/api/v1/watchlist/{movie}", new { contentType = "movie" }), ids);
        Golden("lists-add-watchlist-again", await PutAsync(subject, $"/api/v1/watchlist/{movie}", new { contentType = "movie" }), ids);
        Golden(
            "lists-add-watchlist-unknown",
            await PutAsync(subject, $"/api/v1/watchlist/{Guid.NewGuid()}", new { contentType = "series" }),
            ids);
        Golden("lists-watchlist", await GetAsync(subject, "/api/v1/watchlist"), ids);
        Golden("lists-watchlist-oldest", await GetAsync(subject, "/api/v1/watchlist?oldestFirst=true"), ids);
        Golden("lists-watchlist-invalid-page", await GetAsync(subject, "/api/v1/watchlist?page=0"), ids);

        Golden(
            "lists-title-status",
            await PostAsync(subject, "/api/v1/title-status", new { titleIds = new[] { movie, series, episode } }),
            ids);
        Golden(
            "lists-title-status-duplicated",
            await PostAsync(subject, "/api/v1/title-status", new { titleIds = new[] { movie, movie } }),
            ids);
        Golden(
            "lists-title-status-too-many",
            await PostAsync(
                subject,
                "/api/v1/title-status",
                new { titleIds = Enumerable.Range(0, 51).Select(_ => Guid.NewGuid()).ToArray() }),
            ids);
        Golden(
            "lists-title-status-empty",
            await PostAsync(subject, "/api/v1/title-status", new { titleIds = Array.Empty<Guid>() }),
            ids);

        Golden("lists-remove-favorite", await CallAsync(HttpMethod.Delete, $"/api/v1/favorites/{movie}", subject), ids);
        Golden("lists-remove-watchlist", await CallAsync(HttpMethod.Delete, $"/api/v1/watchlist/{movie}", subject), ids);
        Golden(
            "lists-remove-watchlist-unknown",
            await CallAsync(HttpMethod.Delete, $"/api/v1/watchlist/{Guid.NewGuid()}", subject),
            ids);
        Golden(
            "lists-title-status-after-remove",
            await PostAsync(subject, "/api/v1/title-status", new { titleIds = new[] { movie, series } }),
            ids);
    }

    [Fact]
    public async Task CustomLists_KeepTheirContract()
    {
        var movie = await SeedReferenceAsync("940101", "movie");
        var series = await SeedReferenceAsync("940102", "series");
        var subject = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        var ids = new Dictionary<Guid, string> { [movie] = "movie", [series] = "series" };

        Golden("lists-lists-without-account", await GetAsync(subject, "/api/v1/lists"), ids);
        Golden("lists-list-without-account", await GetAsync(subject, $"/api/v1/lists/{Guid.NewGuid()}"), ids);

        var created = await PostAsync(subject, "/api/v1/lists", new { name = "  Clássicos  ", description = "Para rever" });
        var listId = created.Json().GetProperty("id").GetGuid();
        ids[listId] = "list";
        Golden("lists-create", created, ids);
        Golden("lists-create-invalid-name", await PostAsync(subject, "/api/v1/lists", new { name = " " }), ids);
        Golden(
            "lists-create-long-description",
            await PostAsync(subject, "/api/v1/lists", new { name = "Ok", description = new string('a', 501) }),
            ids);

        Golden(
            "lists-add-title",
            await PutAsync(subject, $"/api/v1/lists/{listId}/titles/{movie}", new { contentType = "movie" }),
            ids);
        Golden(
            "lists-add-title-again",
            await PutAsync(subject, $"/api/v1/lists/{listId}/titles/{movie}", new { contentType = "movie" }),
            ids);
        Golden(
            "lists-add-title-series",
            await PutAsync(subject, $"/api/v1/lists/{listId}/titles/{series}", new { contentType = "series" }),
            ids);
        Golden(
            "lists-add-title-unknown-title",
            await PutAsync(subject, $"/api/v1/lists/{listId}/titles/{Guid.NewGuid()}", new { contentType = "movie" }),
            ids);
        Golden(
            "lists-add-title-unknown-list",
            await PutAsync(subject, $"/api/v1/lists/{Guid.NewGuid()}/titles/{movie}", new { contentType = "movie" }),
            ids);
        Golden(
            "lists-add-title-foreign-list",
            await PutAsync(stranger, $"/api/v1/lists/{listId}/titles/{movie}", new { contentType = "movie" }),
            ids);

        Clock.Advance(TimeSpan.FromMinutes(5));
        Golden(
            "lists-update",
            await PutAsync(subject, $"/api/v1/lists/{listId}", new { name = "Clássicos 2", description = (string?)null }),
            ids);
        Golden(
            "lists-update-unknown",
            await PutAsync(subject, $"/api/v1/lists/{Guid.NewGuid()}", new { name = "X" }),
            ids);
        Golden("lists-update-invalid", await PutAsync(subject, $"/api/v1/lists/{listId}", new { name = "" }), ids);

        Golden("lists-list", await GetAsync(subject, $"/api/v1/lists/{listId}"), ids);
        Golden("lists-list-page", await GetAsync(subject, $"/api/v1/lists/{listId}?page=2&pageSize=1"), ids);
        Golden("lists-list-invalid-page", await GetAsync(subject, $"/api/v1/lists/{listId}?pageSize=0"), ids);
        Golden("lists-list-foreign", await GetAsync(stranger, $"/api/v1/lists/{listId}"), ids);
        Golden("lists-lists", await GetAsync(subject, "/api/v1/lists"), ids);
        Golden("lists-lists-invalid-page", await GetAsync(subject, "/api/v1/lists?page=0"), ids);

        Golden(
            "lists-reorder",
            await PutAsync(subject, $"/api/v1/lists/{listId}/titles/order", new { titleIds = new[] { series, movie } }),
            ids);
        Golden("lists-list-reordered", await GetAsync(subject, $"/api/v1/lists/{listId}"), ids);
        Golden(
            "lists-reorder-changed",
            await PutAsync(subject, $"/api/v1/lists/{listId}/titles/order", new { titleIds = new[] { movie } }),
            ids);
        Golden(
            "lists-reorder-duplicated",
            await PutAsync(subject, $"/api/v1/lists/{listId}/titles/order", new { titleIds = new[] { movie, movie } }),
            ids);
        Golden(
            "lists-reorder-unknown-list",
            await PutAsync(subject, $"/api/v1/lists/{Guid.NewGuid()}/titles/order", new { titleIds = new[] { movie } }),
            ids);

        Golden(
            "lists-remove-title",
            await CallAsync(HttpMethod.Delete, $"/api/v1/lists/{listId}/titles/{movie}", subject),
            ids);
        Golden(
            "lists-remove-title-unknown-list",
            await CallAsync(HttpMethod.Delete, $"/api/v1/lists/{Guid.NewGuid()}/titles/{movie}", subject),
            ids);
        Golden("lists-delete-foreign", await CallAsync(HttpMethod.Delete, $"/api/v1/lists/{listId}", stranger), ids);
        Golden("lists-delete", await CallAsync(HttpMethod.Delete, $"/api/v1/lists/{listId}", subject), ids);
        Golden("lists-delete-again", await CallAsync(HttpMethod.Delete, $"/api/v1/lists/{listId}", subject), ids);
        Golden("lists-list-after-delete", await GetAsync(subject, $"/api/v1/lists/{listId}"), ids);
    }

    [Fact]
    public async Task AddingAFavorite_CreatesTheAccountAndThePreferences()
    {
        var movie = await SeedReferenceAsync("940201", "movie");
        var subject = Guid.NewGuid();

        var added = await PutAsync(subject, $"/api/v1/favorites/{movie}", new { contentType = "movie" });

        Assert.Equal(HttpStatusCode.OK, added.Status);
        Assert.Equal(1, await Fixture.CountAsync("user_accounts", "supabase_user_id", subject));
        Assert.Equal(1, await Fixture.CountAsync("user_favorite_titles", "title_id", movie));
    }

    private Task<ApiResult> PostAsync(Guid subject, string path, object body) =>
        CallAsync(HttpMethod.Post, path, subject, body);

    private async Task<Guid> SeedReferenceAsync(string externalId, string contentType)
    {
        await using var dbContext = Fixture.CreateDbContext();
        var reference = ExternalCatalogReference.Create("tmdb", externalId, contentType, Clock.GetUtcNow());
        dbContext.ExternalCatalogReferences.Add(reference);
        await dbContext.SaveChangesAsync();
        return reference.Id;
    }

    private async Task<Guid> SeedReferenceSortedBeforeAsync(string externalId, string contentType, Guid other)
    {
        while (true)
        {
            var id = await SeedReferenceAsync(externalId, contentType);
            if (string.CompareOrdinal(id.ToString(), other.ToString()) < 0)
            {
                return id;
            }

            await using var dbContext = Fixture.CreateDbContext();
            dbContext.ExternalCatalogReferences.Remove(await dbContext.ExternalCatalogReferences.FindAsync(id)
                ?? throw new InvalidOperationException("Referência semeada não encontrada."));
            await dbContext.SaveChangesAsync();
        }
    }

    private static void Golden(string name, ApiResult result, IReadOnlyDictionary<Guid, string> ids) =>
        GoldenResponse.AssertMatches(name, result, ids);
}
