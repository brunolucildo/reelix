using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Reelix.E2EHost;
using Reelix.Infrastructure.Persistence;
using Reelix.TestSupport;
using Testcontainers.PostgreSql;

namespace Reelix.UnitTests.E2EHost;

/// <summary>The E2E host's contract for spec 0023 (spec 0021, R13 and R14), checked in-process.</summary>
[Trait("Category", "Integration")]
public sealed class E2EHostTests(E2EHostFixture host) : IClassFixture<E2EHostFixture>
{
    private readonly E2EApiFactory _factory = host.Factory;
    private readonly E2EHostSettings _settings = host.Settings;

    [Fact]
    public async Task Ready_AnswersOkOnceTheDatabaseIsMigrated()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(E2EApiFactory.ReadyPath);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Me_AcceptsAnHs256TokenFromTheConfiguredSecretOnly()
    {
        using var jwt = TestJwt.Hs256(_settings.JwtSecret, $"{_settings.SupabaseUrl}/auth/v1");
        using var client = _factory.CreateClient();

        using var valid = await SendAsync(client, "/api/v1/auth/me", jwt.Create(Guid.NewGuid()));
        using var forged = await SendAsync(client, "/api/v1/auth/me", jwt.Create(TestJwt.InvalidSignature, Guid.NewGuid().ToString()));

        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, forged.StatusCode);
    }

    [Fact]
    public async Task Search_ReturnsTheStubCatalogWithFixedIds()
    {
        using var jwt = TestJwt.Hs256(_settings.JwtSecret, $"{_settings.SupabaseUrl}/auth/v1");
        using var client = _factory.CreateClient();

        using var response = await SendAsync(client, "/api/v1/catalog/search?query=e2e", jwt.Create(Guid.NewGuid()));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            ["900001:movie", "900002:movie", "900101:series"],
            body.RootElement.GetProperty("items").EnumerateArray()
                .Select(item => $"{item.GetProperty("externalId").GetString()}:{item.GetProperty("contentType").GetString()}"));
    }

    [Fact]
    public async Task Season_OfTheStubSeriesHasTwoEpisodes()
    {
        using var jwt = TestJwt.Hs256(_settings.JwtSecret, $"{_settings.SupabaseUrl}/auth/v1");
        using var client = _factory.CreateClient();

        using var response = await SendAsync(client, "/api/v1/catalog/tmdb/series/900101/seasons/1", jwt.Create(Guid.NewGuid()));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, body.RootElement.GetProperty("episodes").GetArrayLength());
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string path, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client.SendAsync(request);
    }
}

/// <summary>One migrated container and one host for the class, as the E2E suite will use them.</summary>
public sealed class E2EHostFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public E2EApiFactory Factory { get; private set; } = null!;

    public E2EHostSettings Settings { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _database.StartAsync();
        Settings = new E2EHostSettings(
            E2EHostSettings.DefaultUrls,
            E2EHostSettings.DefaultSupabaseUrl,
            E2EHostSettings.DefaultJwtSecret,
            E2EHostSettings.DefaultAllowedOrigin,
            _database.GetConnectionString());
        await using (var dbContext = new ReelixDbContext(new DbContextOptionsBuilder<ReelixDbContext>().UseNpgsql(Settings.ConnectionString).Options))
        {
            await dbContext.Database.MigrateAsync();
        }

        Factory = new E2EApiFactory(Settings);
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _database.DisposeAsync();
    }
}
