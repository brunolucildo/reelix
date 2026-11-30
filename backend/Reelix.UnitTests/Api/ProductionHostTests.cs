using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Reelix.Api.Hosting;

namespace Reelix.UnitTests.Api;

/// <summary>The production host (spec 0028): required settings, health, no dev surface, proxy and logs.</summary>
public sealed class ProductionHostTests
{
    private static readonly Dictionary<string, string> ValidSettings = new()
    {
        ["ConnectionStrings:Reelix"] = "Host=127.0.0.1;Port=1;Database=reelix;Username=u;Password=secret-password;Timeout=1",
        ["Supabase:Url"] = "https://reelix-prod.supabase.co",
        ["Supabase:ServiceRoleKey"] = "service-role-secret",
        ["Catalog:Tmdb:AccessToken"] = "tmdb-secret",
        ["Catalog:Omdb:ApiKey"] = "omdb-secret",
    };

    private static WebApplicationFactory<Program> Production(string? without = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            foreach (var (key, value) in ValidSettings)
            {
                // An empty value stands for "not configured" and wins over any inherited setting.
                builder.UseSetting(key, key == without ? string.Empty : value);
            }
        });

    public static TheoryData<string> RequiredKeys => new(ProductionConfiguration.RequiredKeys);

    [Theory]
    [MemberData(nameof(RequiredKeys))]
    public void Production_FailsToStartNamingTheMissingKey(string missingKey)
    {
        using var factory = Production(without: missingKey);

        var error = Record.Exception(() => factory.CreateClient());

        var message = Flatten(error);
        Assert.Contains(missingKey, message, StringComparison.Ordinal);
        foreach (var secret in ValidSettings.Values)
        {
            Assert.DoesNotContain(secret, message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Development_DoesNotRequireTheProductionKeys()
    {
        var configuration = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();

        var error = Record.Exception(() =>
            ProductionConfiguration.Validate(configuration, new FakeEnvironment("Development")));

        Assert.Null(error);
    }

    [Fact]
    public void OptionalPush_DisabledWhenNotConfigured()
    {
        var empty = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();

        var disabled = ProductionConfiguration.DisabledOptionalFeatures(empty);

        Assert.Contains(disabled, feature => feature.StartsWith("ExpoPush", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Production_Live_AnswersWithoutTheDatabase()
    {
        using var factory = Production();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Production_Ready_Is503WithoutDetailsWhenTheDatabaseIsDown()
    {
        using var factory = Production();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health/ready");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("Unhealthy", body);
        Assert.DoesNotContain("127.0.0.1", body, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-password", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Production_Health_CarriesTheDeployedVersion()
    {
        using var factory = Production().WithWebHostBuilder(builder => builder.UseSetting("APP_VERSION", "abc1234"));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health/live");

        Assert.Equal("abc1234", Assert.Single(response.Headers.GetValues("X-Reelix-Version")));
    }

    [Theory]
    [InlineData("/swagger/index.html")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/api/v1/dev/auth/config")]
    public async Task Production_DoesNotExposeTheDevelopmentSurface(string path)
    {
        using var factory = Production();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Production_Cors_AllowsNoOriginWhenNoneIsConfigured()
    {
        using var factory = Production();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/auth/me");
        request.Headers.Add("Origin", "https://evil.example");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        using var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task ForwardedHeaders_GiveTheRealClientAndScheme()
    {
        using var factory = Production();
        var options = factory.Services.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var app = builder.Build();
        app.UseForwardedHeaders(options);
        app.MapGet("/echo", (HttpContext context) =>
            $"{context.Request.Scheme} {context.Connection.RemoteIpAddress}");
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/echo");
        request.Headers.Add("X-Forwarded-For", "203.0.113.7");
        request.Headers.Add("X-Forwarded-Proto", "https");

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal("https 203.0.113.7", body);
        await app.DisposeAsync();
    }

    [Fact]
    public async Task RequestLog_HasRouteStatusAndDurationButNoQueryTokenOrEmail()
    {
        await using var host = await SyntheticApiHost.StartAsync(app =>
        {
            app.UseMiddleware<RequestLoggingMiddleware>();
            app.MapGet("/api/v1/lists/{id}", (string id) => Results.Ok());
        });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/lists/abc-123?email=user@example.com");
        request.Headers.Add("Authorization", "Bearer eyJ.secret.token");

        using var response = await host.Client.SendAsync(request);

        var entry = Assert.Single(host.Logs.Entries, e => e.Message.StartsWith("HTTP GET", StringComparison.Ordinal));
        Assert.Contains("/api/v1/lists/{id}", entry.Message, StringComparison.Ordinal);
        Assert.Contains("responded 200 in", entry.Message, StringComparison.Ordinal);
        Assert.Contains("trace", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("abc-123", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("user@example.com", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("secret.token", entry.Message, StringComparison.Ordinal);
    }

    private static string Flatten(Exception? error)
    {
        var parts = new List<string>();
        for (var current = error; current is not null; current = current.InnerException)
        {
            parts.Add(current.Message);
        }

        return string.Join(" | ", parts);
    }

    private sealed class FakeEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = ".";

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
