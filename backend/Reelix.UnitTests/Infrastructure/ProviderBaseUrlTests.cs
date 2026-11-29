using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Reelix.Application.Catalog;
using Reelix.Infrastructure;
using Reelix.Infrastructure.Catalog;

namespace Reelix.UnitTests.Infrastructure;

/// <summary>Provider addresses are configurable for local stubs, never in production (spec 0021, R12).</summary>
public sealed class ProviderBaseUrlTests
{
    public static TheoryData<string, string> Providers => new()
    {
        { "TmdbCatalogProvider", "https://api.themoviedb.org/" },
        { "OmdbCatalogProvider", "https://www.omdbapi.com/" },
        { "IPushSender", "https://exp.host/--/api/v2/" },
        { "ICommentSpoilerClassifier", "https://api.openai.com/v1/" },
    };

    public static TheoryData<string> Keys =>
    [
        "Catalog:Tmdb:BaseUrl", "Catalog:Omdb:BaseUrl", "ExpoPush:BaseUrl", "OpenAI:SpoilerAnalysis:BaseUrl",
    ];

    [Theory]
    [MemberData(nameof(Providers))]
    public void WithoutConfiguration_EachProviderKeepsItsRealAddress(string client, string address)
    {
        using var provider = Build(Environments.Production, []);

        provider.GetRequiredService<IStartupValidator>().Validate();
        var http = provider.GetRequiredService<IHttpClientFactory>().CreateClient(client);

        Assert.Equal(new Uri(address), http.BaseAddress);
    }

    [Fact]
    public async Task InDevelopment_TheCatalogAdapterCallsTheConfiguredLocalServer()
    {
        var handler = new RecordingHandler();
        using var provider = Build(Environments.Development, new()
        {
            ["Catalog:Tmdb:BaseUrl"] = "http://127.0.0.1:5199/tmdb/",
            ["Catalog:Tmdb:AccessToken"] = "local-token",
        }, handler);
        provider.GetRequiredService<IStartupValidator>().Validate();

        await provider.GetRequiredService<TmdbCatalogProvider>()
            .GetGenresAsync(CatalogContentType.Movie, "pt-BR", CancellationToken.None);

        Assert.Equal("http://127.0.0.1:5199/tmdb/3/genre/movie/list?language=pt-BR", handler.RequestUri?.ToString());
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void InProduction_ACustomAddressStopsTheHostFromStarting(string key)
    {
        using var provider = Build(Environments.Production, new() { [key] = "http://127.0.0.1:5199/" });

        var error = Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IStartupValidator>().Validate());
        Assert.Contains(key, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void InTesting_ACustomAddressIsAccepted(string key)
    {
        using var provider = Build("Testing", new() { [key] = "http://127.0.0.1:5199/" });

        provider.GetRequiredService<IStartupValidator>().Validate();
    }

    [Fact]
    public void ARelativeOrNonHttpAddress_IsRejectedEvenInDevelopment()
    {
        using var provider = Build(Environments.Development, new() { ["Catalog:Tmdb:BaseUrl"] = "ftp://example.test/" });

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());
    }

    private static ServiceProvider Build(
        string environment,
        Dictionary<string, string?> settings,
        HttpMessageHandler? primaryHandler = null)
    {
        settings["ConnectionStrings:Reelix"] = "Host=localhost;Database=reelix_test;Username=test;Password=test";
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new Environment(environment));
        services.AddInfrastructure(configuration);
        if (primaryHandler is not null)
        {
            services.ConfigureAll<HttpClientFactoryOptions>(options =>
                options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = primaryHandler));
        }

        return services.BuildServiceProvider();
    }

    private sealed class Environment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;

        public string ApplicationName { get; set; } = "Reelix.Api";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"genres":[]}"""),
            });
        }
    }
}
