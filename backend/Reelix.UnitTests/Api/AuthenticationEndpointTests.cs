using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Reelix.Application.Catalog;
using Reelix.Application.Authentication;
using Reelix.Application.Users;
using Reelix.Domain.Users;
using Reelix.UnitTests.Common;

namespace Reelix.UnitTests.Api;

public sealed class AuthenticationEndpointTests
    : IClassFixture<AuthenticationApiFactory>
{
    private readonly HttpClient _client;
    private readonly AuthenticationApiFactory _factory;

    public AuthenticationEndpointTests(AuthenticationApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task AccountEndpoint_RejectsAnonymousRequest()
    {
        using var response = await _client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SwaggerUi_ExposesCatalogEndpointsInDevelopment()
    {
        using var response = await _client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await response.Content.ReadAsStringAsync();
        Assert.Contains("/api/v1/catalog/search", document);
        Assert.Contains("/api/v1/onboarding", document);
        Assert.Contains("/api/v1/profile", document);
        Assert.Contains("/api/v1/tracking/history", document);
        Assert.Contains("/api/v1/ratings/{targetType}/{targetId}", document);
        Assert.Contains("/api/v1/comments/{targetType}/{targetId}", document);
        Assert.Contains("/api/v1/gamification/dashboard", document);
        Assert.Contains("/api/v1/favorites", document);
        Assert.Contains("/api/v1/lists", document);
        Assert.Contains("Bearer", document);
    }

    [Theory]
    [InlineData("/api/v1/onboarding")]
    [InlineData("/api/v1/profile")]
    [InlineData("/api/v1/catalog/genres?type=movie")]
    [InlineData("/api/v1/tracking/history")]
    [InlineData("/api/v1/favorites")]
    [InlineData("/api/v1/watchlist")]
    [InlineData("/api/v1/lists")]
    [InlineData("/api/v1/ratings/movie/00000000-0000-0000-0000-000000000001")]
    [InlineData("/api/v1/comments/movie/00000000-0000-0000-0000-000000000001")]
    [InlineData("/api/v1/gamification/dashboard")]
    [InlineData("/api/v1/social/friends/00000000-0000-0000-0000-000000000001/profile")]
    [InlineData("/api/v1/social/friends/00000000-0000-0000-0000-000000000001/activities")]
    [InlineData("/api/v1/catalog/search?query=matrix")]
    [InlineData("/api/v1/catalog/discover?type=movie")]
    [InlineData("/api/v1/catalog/tmdb/movie/603")]
    [InlineData("/api/v1/catalog/tmdb/series/1399/seasons/1")]
    [InlineData("/api/v1/catalog/tmdb/series/1399/seasons")]
    [InlineData("/api/v1/profile/00000000-0000-0000-0000-000000000001")]
    [InlineData("/api/v1/tracking/movies/00000000-0000-0000-0000-000000000001")]
    [InlineData("/api/v1/tracking/series")]
    [InlineData("/api/v1/tracking/series/00000000-0000-0000-0000-000000000001/progress?provider=tmdb")]
    [InlineData("/api/v1/ratings/mine")]
    [InlineData("/api/v1/social/users?query=al")]
    [InlineData("/api/v1/social/friend-requests")]
    [InlineData("/api/v1/social/friends")]
    [InlineData("/api/v1/social/feed")]
    [InlineData("/api/v1/notifications/preferences")]
    [InlineData("/api/v1/notifications/inbox")]
    [InlineData("/api/v1/notifications/inbox/unread-count")]
    [InlineData("/api/v1/gamification/statistics")]
    [InlineData("/api/v1/gamification/users/00000000-0000-0000-0000-000000000001/badges")]
    [InlineData("/api/v1/gamification/friends/ranking")]
    public async Task UserEndpoints_RejectAnonymousRequests(string path)
    {
        using var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProfileEndpoint_ReturnsPrivateDefaultsAndUpdatesOnlyProfileFields()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/profile");
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.CreateToken("valid", TestUserIds.Profile));

        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Null(document.RootElement.GetProperty("displayName").GetString());
        Assert.False(document.RootElement.GetProperty("profileIsPublic").GetBoolean());
        Assert.False(document.RootElement.GetProperty("favoritesArePublic").GetBoolean());
        Assert.False(document.RootElement.GetProperty("watchHistoryIsPublic").GetBoolean());
        Assert.False(document.RootElement.TryGetProperty("email", out _));

        using var update = new HttpRequestMessage(HttpMethod.Put, "/api/v1/profile")
        {
            Content = JsonContent.Create(new
            {
                displayName = "  Cinefila  ",
                biography = "Gosto de cinema.",
                profileIsPublic = true,
                favoritesArePublic = false,
                watchHistoryIsPublic = false,
            }),
        };
        update.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.CreateToken("valid", TestUserIds.Profile));

        using var updateResponse = await _client.SendAsync(update);

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        using var updated = JsonDocument.Parse(await updateResponse.Content.ReadAsStringAsync());
        Assert.Equal("Cinefila", updated.RootElement.GetProperty("displayName").GetString());
        Assert.True(updated.RootElement.GetProperty("profileIsPublic").GetBoolean());
    }

    [Fact]
    public async Task ProfileEndpoint_RejectsDisplayNameAboveLimit()
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/profile")
        {
            Content = JsonContent.Create(new
            {
                displayName = new string('x', 51),
                biography = (string?)null,
                profileIsPublic = false,
                favoritesArePublic = false,
                watchHistoryIsPublic = false,
            }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.CreateToken("valid", TestUserIds.Profile));

        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(
            "O nome de exibição pode ter no máximo 50 caracteres.",
            problem.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task PublicProfileEndpoint_EnforcesProfileAndFavoriteVisibility()
    {
        using var preferencesRequest = new HttpRequestMessage(HttpMethod.Put, "/api/v1/onboarding/progress")
        {
            Content = JsonContent.Create(new
            {
                currentStep = "favoriteMovies",
                movieGenreIds = Array.Empty<int>(),
                seriesGenreIds = Array.Empty<int>(),
                favoriteMovieIds = new[] { CatalogEndpointTestServices.TitleId },
                favoriteSeriesIds = Array.Empty<Guid>(),
            }),
        };
        preferencesRequest.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.CreateToken("valid", TestUserIds.PublicProfile));
        using var preferencesResponse = await _client.SendAsync(preferencesRequest);
        Assert.Equal(HttpStatusCode.OK, preferencesResponse.StatusCode);

        var profilePath = $"/api/v1/profile/{_factory.GetAccountId(TestUserIds.PublicProfile)}";
        using var privateRequest = new HttpRequestMessage(HttpMethod.Get, profilePath);
        privateRequest.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.CreateToken("valid", TestUserIds.Onboarding));
        using var privateResponse = await _client.SendAsync(privateRequest);
        Assert.Equal(HttpStatusCode.NotFound, privateResponse.StatusCode);

        await UpdateProfileAsync(profileIsPublic: true, favoritesArePublic: false);
        using var publicRequest = new HttpRequestMessage(HttpMethod.Get, profilePath);
        publicRequest.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.CreateToken("valid", TestUserIds.Onboarding));
        using var publicResponse = await _client.SendAsync(publicRequest);
        Assert.Equal(HttpStatusCode.OK, publicResponse.StatusCode);
        using var publicProfile = JsonDocument.Parse(await publicResponse.Content.ReadAsStringAsync());
        Assert.Empty(publicProfile.RootElement.GetProperty("favoriteMovieIds").EnumerateArray());
        Assert.False(publicProfile.RootElement.TryGetProperty("email", out _));

        await UpdateProfileAsync(profileIsPublic: true, favoritesArePublic: true);
        using var favoritesRequest = new HttpRequestMessage(HttpMethod.Get, profilePath);
        favoritesRequest.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.CreateToken("valid", TestUserIds.Onboarding));
        using var favoritesResponse = await _client.SendAsync(favoritesRequest);
        using var profileWithFavorites = JsonDocument.Parse(await favoritesResponse.Content.ReadAsStringAsync());
        Assert.Equal(
            CatalogEndpointTestServices.TitleId,
            Assert.Single(profileWithFavorites.RootElement.GetProperty("favoriteMovieIds").EnumerateArray()).GetGuid());

        async Task UpdateProfileAsync(bool profileIsPublic, bool favoritesArePublic)
        {
            using var update = new HttpRequestMessage(HttpMethod.Put, "/api/v1/profile")
            {
                Content = JsonContent.Create(new
                {
                    displayName = "Cinefila",
                    biography = "Gosto de cinema.",
                    profileIsPublic,
                    favoritesArePublic,
                    watchHistoryIsPublic = false,
                }),
            };
            update.Headers.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                _factory.CreateToken("valid", TestUserIds.PublicProfile));
            using var response = await _client.SendAsync(update);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task OnboardingEndpoint_PersistsCompletionForAuthenticatedAccount()
    {
        using var completeRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/onboarding/complete");
        completeRequest.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.CreateToken("valid", TestUserIds.Onboarding));

        using var completeResponse = await _client.SendAsync(completeRequest);

        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);
        using var complete = JsonDocument.Parse(await completeResponse.Content.ReadAsStringAsync());
        Assert.True(complete.RootElement.GetProperty("isComplete").GetBoolean());

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/onboarding");
        getRequest.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.CreateToken("valid", TestUserIds.Onboarding));
        using var getResponse = await _client.SendAsync(getRequest);

        using var saved = JsonDocument.Parse(await getResponse.Content.ReadAsStringAsync());
        Assert.True(saved.RootElement.GetProperty("isComplete").GetBoolean());
        Assert.Equal("completed", saved.RootElement.GetProperty("currentStep").GetString());
    }

    [Fact]
    public async Task OnboardingEndpoint_RejectsFavoriteTitleMissingFromCatalog()
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/onboarding/progress")
        {
            Content = JsonContent.Create(new
            {
                currentStep = "favoriteMovies",
                movieGenreIds = Array.Empty<int>(),
                seriesGenreIds = Array.Empty<int>(),
                favoriteMovieIds = new[] { Guid.NewGuid() },
                favoriteSeriesIds = Array.Empty<Guid>(),
            }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.CreateToken("valid", TestUserIds.Onboarding));

        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Preferências de onboarding inválidas.", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal(
            "Um ou mais filmes favoritos não estão no catálogo.",
            problem.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task DevelopmentAuthHelper_ProvidesLocalPageAndSupabaseUrl()
    {
        using var pageResponse = await _client.GetAsync("/dev-auth.html");
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("Gerar token para o Swagger", await pageResponse.Content.ReadAsStringAsync());

        using var configResponse = await _client.GetAsync("/api/v1/dev/auth/config");
        Assert.Equal(HttpStatusCode.OK, configResponse.StatusCode);
        using var config = JsonDocument.Parse(await configResponse.Content.ReadAsStringAsync());
        Assert.Equal(
            "https://reelix-test.supabase.co",
            config.RootElement.GetProperty("supabaseUrl").GetString());
    }

    [Fact]
    public async Task CatalogSearch_RequiresAuthenticationAndReturnsNormalizedTitle()
    {
        using var anonymousResponse = await _client.GetAsync(
            "/api/v1/catalog/search?query=matrix&type=movie&provider=tmdb");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/v1/catalog/search?query=matrix&type=movie&provider=tmdb");
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.CreateToken("valid"));

        using var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var title = Assert.Single(document.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal(
            CatalogEndpointTestServices.TitleId,
            title.GetProperty("id").GetGuid());
        Assert.Equal("tmdb", title.GetProperty("provider").GetString());
        Assert.Equal("movie", title.GetProperty("contentType").GetString());
        Assert.Equal("A Test Movie", title.GetProperty("title").GetString());
    }

    [Fact]
    public async Task AccountEndpoint_AllowsPreflightFromConfiguredWebOrigin()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/auth/me");
        request.Headers.Add("Origin", "http://localhost:8081");
        request.Headers.Add("Access-Control-Request-Method", "GET");
        request.Headers.Add("Access-Control-Request-Headers", "authorization");

        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(
            "http://localhost:8081",
            response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains(
            "authorization",
            response.Headers.GetValues("Access-Control-Allow-Headers").Single()
                .ToLowerInvariant());
    }

    [Theory]
    [InlineData("invalid-signature")]
    [InlineData("expired")]
    [InlineData("wrong-issuer")]
    [InlineData("wrong-audience")]
    public async Task AccountEndpoint_RejectsInvalidJwt(string tokenScenario)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.CreateToken(tokenScenario));

        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public void JwtBearerConfiguration_ValidatesSignatureIssuerAudienceAndLifetime()
    {
        var options = _factory.Services
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);
        var validation = options.TokenValidationParameters;

        Assert.True(validation.ValidateIssuerSigningKey);
        Assert.True(validation.ValidateIssuer);
        Assert.True(validation.ValidateAudience);
        Assert.True(validation.ValidateLifetime);
        Assert.Equal("https://reelix-test.supabase.co/auth/v1", validation.ValidIssuer);
        Assert.Equal("authenticated", validation.ValidAudience);
        Assert.Contains(SecurityAlgorithms.EcdsaSha256, validation.ValidAlgorithms!);
        Assert.Contains(SecurityAlgorithms.RsaSha256, validation.ValidAlgorithms!);
        Assert.Contains(SecurityAlgorithms.HmacSha256, validation.ValidAlgorithms!);
    }
}
