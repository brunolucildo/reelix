using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Reelix.Domain.Catalog;

namespace Reelix.UnitTests.Characterization;

/// <summary>
/// Plumbing of the Batch 0 of spec 0016 (Ratings, Social, Users and Authentication over HTTP and
/// PostgreSQL). Golden files live in <c>Golden/0016</c>; ids created by the server are named as
/// they appear, and a paging cursor is decoded so the golden file pins what it points to.
/// </summary>
public abstract partial class Spec0016CharacterizationBase(PostgresCharacterizationFixture fixture)
    : CharacterizationTestBase(fixture)
{
    private readonly Dictionary<Guid, string> _names = [];

    protected IReadOnlyDictionary<Guid, string> Names => _names;

    /// <summary>Gives a generated id a stable name in the golden files.</summary>
    protected Guid Name(Guid id, string name)
    {
        _names[id] = name;
        return id;
    }

    /// <summary>Names an id read from a JSON response at <paramref name="property"/>.</summary>
    protected Guid NameFrom(ApiResult result, string property, string name) =>
        Name(result.Json().GetProperty(property).GetGuid(), name);

    protected Task<ApiResult> SendAsync(HttpMethod method, Guid subject, string path, object? body = null) =>
        CallAsync(method, path, subject, body);

    protected Task<ApiResult> PostAsync(Guid subject, string path, object? body = null) =>
        CallAsync(HttpMethod.Post, path, subject, body);

    protected Task<ApiResult> DeleteAsync(Guid subject, string path) =>
        CallAsync(HttpMethod.Delete, path, subject);

    /// <summary>Sends a raw JSON body, to pin how enum and optional members are accepted.</summary>
    protected async Task<ApiResult> SendJsonAsync(HttpMethod method, Guid subject, string path, string json)
    {
        using var request = Fixture.PushEnabled.Request(method, path, subject);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        using var client = Fixture.PushEnabled.CreateClient();
        using var response = await client.SendAsync(request);
        var headers = response.Headers
            .Concat(response.Content.Headers)
            .ToDictionary(header => header.Key, header => string.Join(",", header.Value));
        return new ApiResult(
            response.StatusCode,
            await response.Content.ReadAsStringAsync(),
            response.Content.Headers.ContentType?.MediaType,
            headers);
    }

    protected void Golden(string name, ApiResult result) =>
        GoldenResponse.AssertMatches(name, Normalize(result), _names, spec: "0016");

    /// <summary>Creates an account through <c>GET /auth/me</c> and, when given, a profile through <c>PUT /profile</c>.</summary>
    protected async Task<TestAccount> AccountAsync(string name, object? profile = null)
    {
        var subject = Guid.NewGuid();
        var me = await GetAsync(subject, "/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.Status);
        var accountId = Name(me.Json().GetProperty("id").GetGuid(), name);
        Name(subject, $"{name}-subject");
        if (profile is not null)
        {
            var saved = await PutAsync(subject, "/api/v1/profile", profile);
            Assert.Equal(HttpStatusCode.OK, saved.Status);
        }

        return new TestAccount(subject, accountId);
    }

    protected async Task<Guid> SeedTitleAsync(string externalId, string contentType, string name)
    {
        await using var dbContext = Fixture.CreateDbContext();
        var reference = ExternalCatalogReference.Create("tmdb", externalId, contentType, Clock.GetUtcNow());
        dbContext.ExternalCatalogReferences.Add(reference);
        await dbContext.SaveChangesAsync();
        return Name(reference.Id, name);
    }

    protected async Task<Guid> SeedEpisodeAsync(string externalId, Guid seriesId, string name)
    {
        var episodeId = await SeedTitleAsync(externalId, "episode", name);
        await using var dbContext = Fixture.CreateDbContext();
        dbContext.CatalogEpisodeSeries.Add(CatalogEpisodeSeries.Create(episodeId, seriesId));
        await dbContext.SaveChangesAsync();
        return episodeId;
    }

    /// <summary>Calls <paramref name="send"/> until the policy rejects it; returns the attempts accepted before the 429.</summary>
    protected static async Task<int> CountUntilRejectedAsync(Func<Task<ApiResult>> send, int maximum = 30)
    {
        for (var attempt = 0; attempt < maximum; attempt++)
        {
            var result = await send();
            if (result.Status == HttpStatusCode.TooManyRequests)
            {
                return attempt;
            }
        }

        return maximum;
    }

    private ApiResult Normalize(ApiResult result)
    {
        if (string.IsNullOrWhiteSpace(result.Body) || result.Body[0] != '{')
        {
            return result;
        }

        var node = JsonNode.Parse(result.Body)!.AsObject();
        if (node["nextCursor"] is JsonValue cursor && cursor.TryGetValue<string>(out var encoded))
        {
            node["nextCursor"] = "decoded:" + Decode(encoded);
        }

        return result with { Body = node.ToJsonString() };
    }

    private static string Decode(string encoded)
    {
        var base64 = encoded.Replace('-', '+').Replace('_', '/');
        base64 = base64.PadRight(base64.Length + ((4 - (base64.Length % 4)) % 4), '=');
        var json = Encoding.UTF8.GetString(Convert.FromBase64String(base64));
        return GuidPattern().Replace(json, match => match.Value.ToLowerInvariant());
    }

    [GeneratedRegex("[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12}")]
    private static partial Regex GuidPattern();
}
