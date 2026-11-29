using System.Net;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Catalog;

namespace Reelix.UnitTests.Characterization;

/// <summary>
/// Spec 0015 (R8): the reads of Tracking and Lists (including <c>POST /title-status</c>) answer a
/// subject without an account like a new account and create no <c>user_accounts</c> row; the
/// reads that do not touch the catalog provider write nothing at all. The writes still provision
/// the account (and, for a favorite, the preferences row).
/// </summary>
[Trait("Category", "Integration")]
[Collection(PostgresCharacterizationCollection.Name)]
public sealed class TrackingListsReadsDoNotCreateAccountsTests(PostgresCharacterizationFixture fixture)
    : CharacterizationTestBase(fixture)
{
    public static TheoryData<string> Reads => new()
    {
        "/api/v1/tracking/history",
        "/api/v1/tracking/series",
        "/api/v1/favorites",
        "/api/v1/watchlist",
        "/api/v1/lists",
    };

    [Theory]
    [MemberData(nameof(Reads))]
    public async Task ARead_ByASubjectWithoutAnAccount_WritesNothing(string path)
    {
        var subject = Guid.NewGuid();
        Fixture.Commands.Clear();

        var response = await GetAsync(subject, path);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Empty(Fixture.Commands.Writes());
        Assert.Equal(0, await Fixture.CountAsync("user_accounts", "supabase_user_id", subject));
    }

    [Fact]
    public async Task TheCatalogBackedReadsAndTitleStatus_CreateNoAccount()
    {
        var movie = await SeedReferenceAsync("950001", "movie");
        var series = await SeedReferenceAsync("950002", "series");
        var subject = Guid.NewGuid();
        Fixture.Commands.Clear();

        var status = await GetAsync(subject, $"/api/v1/tracking/movies/{movie}");
        var progress = await GetAsync(subject, $"/api/v1/tracking/series/{series}/progress?provider=omdb");
        var list = await GetAsync(subject, $"/api/v1/lists/{Guid.NewGuid()}");
        var titleStatus = await CallAsync(
            HttpMethod.Post,
            "/api/v1/title-status",
            subject,
            new { titleIds = new[] { movie, series } });

        Assert.Equal(HttpStatusCode.OK, status.Status);
        Assert.Equal(HttpStatusCode.OK, progress.Status);
        Assert.Equal(HttpStatusCode.NotFound, list.Status);
        Assert.Equal(HttpStatusCode.OK, titleStatus.Status);
        Assert.Empty(Fixture.Commands.Writes());
        Assert.Equal(0, await Fixture.CountAsync("user_accounts", "supabase_user_id", subject));
    }

    [Fact]
    public async Task AFavorite_ProvisionsTheAccountAndThePreferencesRow()
    {
        var movie = await SeedReferenceAsync("950101", "movie");
        var subject = Guid.NewGuid();

        var added = await PutAsync(subject, $"/api/v1/favorites/{movie}", new { contentType = "movie" });
        var accountId = (await GetAccountIdAsync(subject))!.Value;

        Assert.Equal(HttpStatusCode.OK, added.Status);
        Assert.Equal(1, await Fixture.CountAsync("user_preferences", "account_id", accountId));
        Assert.Equal(1, await Fixture.CountAsync("user_favorite_titles", "account_id", accountId));
    }

    private async Task<Guid?> GetAccountIdAsync(Guid subject)
    {
        await using var dbContext = Fixture.CreateDbContext();
        return await dbContext.UserAccounts
            .Where(account => account.SupabaseUserId == subject)
            .Select(account => (Guid?)account.Id)
            .SingleOrDefaultAsync();
    }

    private async Task<Guid> SeedReferenceAsync(string externalId, string contentType)
    {
        await using var dbContext = Fixture.CreateDbContext();
        var reference = ExternalCatalogReference.Create("tmdb", externalId, contentType, Clock.GetUtcNow());
        dbContext.ExternalCatalogReferences.Add(reference);
        await dbContext.SaveChangesAsync();
        return reference.Id;
    }
}
