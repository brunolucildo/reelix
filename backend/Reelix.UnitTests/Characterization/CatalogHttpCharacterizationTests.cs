using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Options;
using Reelix.Application.Catalog;
using Reelix.Infrastructure.Catalog;
using Reelix.UnitTests.Api;

namespace Reelix.UnitTests.Characterization;

/// <summary>
/// Batch 0 of spec 0015 for the six Catalog routes: the real TMDB and OMDb adapters run over a fake
/// HTTP API, so status, problem <c>title</c>/<c>type</c>/<c>code</c>, <c>Retry-After</c> and the
/// success JSON are pinned from the provider response to the HTTP answer. Recorded on the code
/// before the refactoring (golden files in <c>Golden/0015</c>).
/// </summary>
public sealed class CatalogHttpCharacterizationTests : IClassFixture<CatalogCharacterizationApiFactory>
{
    private const string Tmdb = "api.themoviedb.org/";
    private const string Omdb = "www.omdbapi.com/";

    private const string MoviePage =
        """
        {"page":1,"total_pages":3,"total_results":41,"results":[
          {"id":603,"title":"Matrix","original_title":"The Matrix","overview":"Neo.","genre_ids":[28,878],
           "release_date":"1999-03-31","original_language":"en","poster_path":"/p.jpg","backdrop_path":"/b.jpg"},
          {"id":0,"title":"Ignored"},
          {"id":604,"title":"  "}
        ]}
        """;

    private readonly CatalogCharacterizationApiFactory _factory;
    private readonly HttpClient _client;

    public CatalogHttpCharacterizationTests(CatalogCharacterizationApiFactory factory)
    {
        _factory = factory;
        _factory.Http.Reset();
        _factory.Omdb.ApiKey = "test-omdb-key";
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Genres_Success_FiltersInvalidEntries()
    {
        _factory.Http.OnJson(
            Tmdb + "3/genre/tv/list",
            """{"genres":[{"id":18,"name":"Drama"},{"id":0,"name":"Zero"},{"id":10765,"name":" Sci-Fi "},{"id":99,"name":""}]}""");

        await AssertGoldenAsync("catalog-genres-ok", "/api/v1/catalog/genres?type=series&language=it-IT");
    }

    [Theory]
    [InlineData("catalog-genres-invalid-type", "/api/v1/catalog/genres?type=anime")]
    [InlineData("catalog-genres-invalid-provider", "/api/v1/catalog/genres?provider=zzz")]
    [InlineData("catalog-genres-provider-not-supported", "/api/v1/catalog/genres?provider=omdb")]
    [InlineData("catalog-genres-invalid-language", "/api/v1/catalog/genres?language=abcdefghijklmnopq")]
    public async Task Genres_InvalidRequests(string golden, string path) =>
        await AssertGoldenAsync(golden, path);

    [Fact]
    public async Task Genres_ProviderError_CarriesOnlyTheType()
    {
        _factory.Http.On(Tmdb + "3/genre/movie/list", _ => RateLimited(30));

        await AssertGoldenAsync("catalog-genres-provider-error", "/api/v1/catalog/genres?language=pt-PT");
    }

    [Fact]
    public async Task Search_Movie_Success()
    {
        _factory.Http.OnJson(Tmdb + "3/search/movie", MoviePage);

        await AssertGoldenAsync(
            "catalog-search-movie-ok",
            "/api/v1/catalog/search?query=%20matrix%20&type=MOVIE&page=1&language=pt-BR");
    }

    [Fact]
    public async Task Search_Multi_Success_UsesTheMediaType()
    {
        _factory.Http.OnJson(
            Tmdb + "3/search/multi",
            """
            {"page":2,"total_pages":0,"total_results":-1,"results":[
              {"id":1399,"media_type":"tv","name":"Game of Thrones","original_name":"Game of Thrones","first_air_date":"2011-04-17","genre_ids":[18]},
              {"id":603,"media_type":"movie","title":"Matrix","release_date":"bad-date"},
              {"id":17,"media_type":"person","name":"Someone"}
            ]}
            """);

        await AssertGoldenAsync("catalog-search-multi-ok", "/api/v1/catalog/search?query=got&page=2");
    }

    [Fact]
    public async Task Search_Omdb_Success()
    {
        _factory.Http.OnJson(
            Omdb,
            """{"Response":"True","totalResults":"25","Search":[{"imdbID":"tt0133093","Type":"movie","Title":"The Matrix","Year":"1999","Poster":"N/A"},{"imdbID":"tt0944947","Type":"series","Title":"Game of Thrones","Year":"2011–2019"},{"imdbID":"tt1","Type":"game","Title":"Game"}]}""");

        await AssertGoldenAsync("catalog-search-omdb-ok", "/api/v1/catalog/search?query=matrix&provider=OMDB&page=3");
    }

    [Theory]
    [InlineData("catalog-search-invalid-provider", "/api/v1/catalog/search?query=matrix&provider=zzz")]
    [InlineData("catalog-search-invalid-type", "/api/v1/catalog/search?query=matrix&type=anime")]
    [InlineData("catalog-search-empty-query", "/api/v1/catalog/search?query=%20%20")]
    [InlineData("catalog-search-page-zero", "/api/v1/catalog/search?query=matrix&page=0")]
    [InlineData("catalog-search-invalid-language", "/api/v1/catalog/search?query=matrix&language=")]
    public async Task Search_InvalidRequests(string golden, string path) =>
        await AssertGoldenAsync(golden, path);

    public static TheoryData<string> TmdbFailures => new()
    {
        "rate-limited",
        "rate-limited-without-hint",
        "server-error",
        "unauthorized",
        "forbidden",
        "bad-request",
        "invalid-json",
        "null-json",
        "unreachable",
        "timeout",
    };

    [Theory]
    [MemberData(nameof(TmdbFailures))]
    public async Task Search_TmdbFailure_IsTranslatedToTheDetailedProblem(string failure)
    {
        _factory.Http.On(Tmdb + "3/search/movie", _ => Failure(failure));

        await AssertGoldenAsync(
            $"catalog-search-error-{failure}",
            "/api/v1/catalog/search?query=matrix&type=movie");
    }

    public static TheoryData<string, string> OmdbFailures => new()
    {
        { "rate-limited", """{"Response":"False","Error":"Request limit reached!"}""" },
        { "invalid-key", """{"Response":"False","Error":"Invalid API key!"}""" },
        { "other", """{"Response":"False","Error":"Something else."}""" },
        { "not-found", """{"Response":"False","Error":"Movie not found!"}""" },
    };

    [Theory]
    [MemberData(nameof(OmdbFailures))]
    public async Task Search_OmdbFailure_IsTranslatedToTheDetailedProblem(string failure, string json)
    {
        _factory.Http.OnJson(Omdb, json);

        await AssertGoldenAsync(
            $"catalog-search-omdb-error-{failure}",
            "/api/v1/catalog/search?query=matrix&provider=omdb");
    }

    [Fact]
    public async Task Search_OmdbWithoutKey_IsNotConfigured()
    {
        _factory.Omdb.ApiKey = null;

        await AssertGoldenAsync(
            "catalog-search-omdb-not-configured",
            "/api/v1/catalog/search?query=matrix&provider=omdb");
    }

    [Fact]
    public async Task Discover_Popular_Success()
    {
        _factory.Http.OnJson(Tmdb + "3/discover/movie", MoviePage);

        await AssertGoldenAsync(
            "catalog-discover-popular-ok",
            "/api/v1/catalog/discover?type=movie&section=POPULAR&genreIds=28&genreIds=12&page=7&language=es-ES");
    }

    [Fact]
    public async Task Discover_UpcomingSeries_Success()
    {
        _factory.Http.OnJson(
            Tmdb + "3/discover/tv",
            """{"page":1,"total_pages":1,"total_results":1,"results":[{"id":1399,"name":"Game of Thrones","first_air_date":"2011-04-17","genre_ids":[18,18,0]}]}""");

        using var response = await SendAsync("/api/v1/catalog/discover?type=series&section=upcoming&page=8");
        GoldenResponse.AssertMatches(
            "catalog-discover-upcoming-ok",
            await ToResultAsync(response));
    }

    [Theory]
    [InlineData("catalog-discover-omdb", "/api/v1/catalog/discover?type=movie&section=popular&provider=omdb")]
    [InlineData("catalog-discover-invalid-section", "/api/v1/catalog/discover?type=movie&section=classic")]
    [InlineData("catalog-discover-invalid-type", "/api/v1/catalog/discover?type=anime&section=popular")]
    [InlineData("catalog-discover-invalid-provider", "/api/v1/catalog/discover?type=movie&section=popular&provider=zzz")]
    [InlineData("catalog-discover-repeated-genres", "/api/v1/catalog/discover?type=movie&section=popular&genreIds=28&genreIds=28")]
    [InlineData("catalog-discover-page-zero", "/api/v1/catalog/discover?type=movie&section=popular&page=0")]
    public async Task Discover_InvalidRequests(string golden, string path) =>
        await AssertGoldenAsync(golden, path);

    [Fact]
    public async Task Details_Movie_Success()
    {
        _factory.Http.OnJson(
            Tmdb + "3/movie/603",
            """{"id":603,"title":"Matrix","original_title":"The Matrix","overview":"","genres":[{"id":28,"name":"Ação"},{"id":878,"name":"ação"}],"release_date":"1999-03-31","runtime":136,"poster_path":"p.jpg"}""");

        await AssertGoldenAsync("catalog-details-movie-ok", "/api/v1/catalog/tmdb/movie/603");
    }

    [Fact]
    public async Task Details_Series_Success()
    {
        _factory.Http.OnJson(
            Tmdb + "3/tv/1399",
            """{"id":1399,"name":"Game of Thrones","original_name":"Game of Thrones","first_air_date":"2011-04-17","runtime":0,"seasons":[{"season_number":1}]}""");

        await AssertGoldenAsync("catalog-details-series-ok", "/api/v1/catalog/TMDB/Series/1399?language=en-US");
    }

    [Fact]
    public async Task Details_Omdb_Success()
    {
        _factory.Http.OnJson(
            Omdb,
            """{"Response":"True","imdbID":"tt0133093","Type":"movie","Title":"The Matrix","Year":"1999","Released":"31 Mar 1999","Genre":"Action, Sci-Fi","Runtime":"136 min","Poster":"https://img/p.jpg","Plot":"Neo."}""");

        await AssertGoldenAsync("catalog-details-omdb-ok", "/api/v1/catalog/omdb/movie/tt0133093");
    }

    [Fact]
    public async Task Details_NotFound_IsTheStatusCodePageProblem()
    {
        _factory.Http.OnJson(Tmdb + "3/movie/999", "{}", HttpStatusCode.NotFound);

        await AssertGoldenAsync("catalog-details-not-found", "/api/v1/catalog/tmdb/movie/999");
    }

    [Fact]
    public async Task Details_OmdbNotFound_IsTheDetailedTitleNotFoundProblem()
    {
        _factory.Http.OnJson(Omdb, """{"Response":"False","Error":"Incorrect IMDb ID. Movie not found!"}""");

        await AssertGoldenAsync("catalog-details-omdb-not-found", "/api/v1/catalog/omdb/movie/tt0000000");
    }

    [Theory]
    [InlineData("catalog-details-invalid-external-id", "/api/v1/catalog/tmdb/movie/abc")]
    [InlineData("catalog-details-invalid-content-type", "/api/v1/catalog/tmdb/anime/603")]
    [InlineData("catalog-details-invalid-provider", "/api/v1/catalog/zzz/movie/603")]
    [InlineData("catalog-details-long-external-id", "/api/v1/catalog/tmdb/movie/12345678901234567890123456789012345678901234567890123456789012345")]
    public async Task Details_InvalidRequests(string golden, string path) =>
        await AssertGoldenAsync(golden, path);

    [Fact]
    public async Task Season_Success()
    {
        _factory.Http.OnJson(
            Tmdb + "3/tv/1399/season/1",
            """
            {"name":"Temporada 1","season_number":1,"air_date":"2011-04-17","episodes":[
              {"id":63056,"episode_number":1,"name":"Winter Is Coming","overview":"","air_date":"2011-04-17","runtime":62,"still_path":"/s.jpg"},
              {"id":63057,"episode_number":2,"name":"The Kingsroad","air_date":null,"runtime":0},
              {"id":0,"episode_number":3,"name":"Ignored"}
            ]}
            """);

        await AssertGoldenAsync("catalog-season-ok", "/api/v1/catalog/tmdb/series/1399/seasons/1");
    }

    [Fact]
    public async Task Season_NotFound()
    {
        _factory.Http.OnJson(Tmdb + "3/tv/1399/season/9", "{}", HttpStatusCode.NotFound);

        await AssertGoldenAsync("catalog-season-not-found", "/api/v1/catalog/tmdb/series/1399/seasons/9");
    }

    [Theory]
    [InlineData("catalog-season-negative", "/api/v1/catalog/tmdb/series/1399/seasons/-1")]
    [InlineData("catalog-season-invalid-provider", "/api/v1/catalog/zzz/series/1399/seasons/1")]
    [InlineData("catalog-season-invalid-external-id", "/api/v1/catalog/tmdb/series/x1/seasons/1")]
    public async Task Season_InvalidRequests(string golden, string path) =>
        await AssertGoldenAsync(golden, path);

    [Fact]
    public async Task Season_ProviderError_IsTheDetailedProblem()
    {
        _factory.Http.On(Tmdb + "3/tv/1399/season/2", _ => RateLimited(30));

        await AssertGoldenAsync("catalog-season-error", "/api/v1/catalog/tmdb/series/1399/seasons/2");
    }

    [Fact]
    public async Task Seasons_Success_OrdersAndDropsNegativeSeasons()
    {
        _factory.Http.OnJson(
            Tmdb + "3/tv/1399",
            """{"id":1399,"name":"GoT","seasons":[{"season_number":2,"name":"Temporada 2","air_date":"2012-04-01"},{"season_number":0,"name":"Especiais"},{"season_number":-1,"name":"x"},{"season_number":1,"name":" ","air_date":"2011-04-17"}]}""");

        await AssertGoldenAsync("catalog-seasons-ok", "/api/v1/catalog/tmdb/series/1399/seasons");
    }

    [Fact]
    public async Task Seasons_Omdb_Success()
    {
        _factory.Http.OnJson(Omdb, """{"Response":"True","imdbID":"tt0944947","Type":"series","Title":"GoT","totalSeasons":"3"}""");

        await AssertGoldenAsync("catalog-seasons-omdb-ok", "/api/v1/catalog/omdb/series/tt0944947/seasons");
    }

    [Fact]
    public async Task Seasons_NotFound()
    {
        _factory.Http.OnJson(Tmdb + "3/tv/77", "{}", HttpStatusCode.NotFound);

        await AssertGoldenAsync("catalog-seasons-not-found", "/api/v1/catalog/tmdb/series/77/seasons");
    }

    [Fact]
    public async Task Seasons_InvalidProvider()
    {
        await AssertGoldenAsync("catalog-seasons-invalid-provider", "/api/v1/catalog/zzz/series/77/seasons");
    }

    private async Task AssertGoldenAsync(string golden, string path)
    {
        using var response = await SendAsync(path);
        GoldenResponse.AssertMatches(golden, await ToResultAsync(response), providerCalls: _factory.Http.Requests);
    }

    private Task<HttpResponseMessage> SendAsync(string path)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.CreateToken("valid", Guid.NewGuid()));
        return _client.SendAsync(request);
    }

    private static async Task<ApiResult> ToResultAsync(HttpResponseMessage response)
    {
        var headers = response.Headers
            .Concat(response.Content.Headers)
            .ToDictionary(header => header.Key, header => string.Join(",", header.Value));
        return new ApiResult(
            response.StatusCode,
            await response.Content.ReadAsStringAsync(),
            response.Content.Headers.ContentType?.MediaType,
            headers);
    }

    private static HttpResponseMessage RateLimited(int seconds)
    {
        var response = FakeCatalogHttp.Json("{}", HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(seconds));
        return response;
    }

    private static HttpResponseMessage Failure(string failure) => failure switch
    {
        "rate-limited" => RateLimited(30),
        "rate-limited-without-hint" => FakeCatalogHttp.Json("{}", HttpStatusCode.TooManyRequests),
        "server-error" => FakeCatalogHttp.Json("{}", HttpStatusCode.BadGateway),
        "unauthorized" => FakeCatalogHttp.Json("{}", HttpStatusCode.Unauthorized),
        "forbidden" => FakeCatalogHttp.Json("{}", HttpStatusCode.Forbidden),
        "bad-request" => FakeCatalogHttp.Json("{}", HttpStatusCode.BadRequest),
        "invalid-json" => FakeCatalogHttp.Json("{not json"),
        "null-json" => FakeCatalogHttp.Json("null"),
        "unreachable" => throw new HttpRequestException("connection refused"),
        "timeout" => throw new TaskCanceledException("timeout"),
        _ => throw new ArgumentOutOfRangeException(nameof(failure)),
    };
}

/// <summary>
/// In-memory host (no database) whose catalog uses the real TMDB and OMDb adapters over
/// <see cref="FakeCatalogHttp"/>. The reference ids come from the fake repository of
/// <see cref="AuthenticationApiFactory"/>, so they are stable.
/// </summary>
public sealed class CatalogCharacterizationApiFactory : AuthenticationApiFactory
{
    public FakeCatalogHttp Http { get; } = new();

    public OmdbCatalogOptions Omdb { get; } = new() { ApiKey = "test-omdb-key" };

    protected override void ConfigureTestOverrides(IServiceCollection services)
    {
        services.RemoveAll<ICatalogProvider>();
        services.RemoveAll<ICatalogGenreProvider>();
        services.AddScoped<ICatalogProvider>(provider => provider.GetRequiredService<TmdbCatalogProvider>());
        services.AddScoped<ICatalogProvider>(provider => provider.GetRequiredService<OmdbCatalogProvider>());
        services.AddScoped<ICatalogGenreProvider>(provider => provider.GetRequiredService<TmdbCatalogProvider>());
        services.AddSingleton(Options.Create(new TmdbCatalogOptions { AccessToken = "test-tmdb-token" }));
        services.AddSingleton(Options.Create(Omdb));
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(handler => handler.PrimaryHandler = Http));
    }
}
