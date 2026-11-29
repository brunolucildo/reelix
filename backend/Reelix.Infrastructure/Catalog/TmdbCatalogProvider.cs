using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Reelix.Application.Catalog;
using Reelix.Application.Errors;

using static Reelix.Infrastructure.Catalog.TmdbMapping;
namespace Reelix.Infrastructure.Catalog;

public sealed class TmdbCatalogOptions
{
    public const string SectionName = "Catalog:Tmdb";

    public const string DefaultBaseUrl = "https://api.themoviedb.org/";

    public string? AccessToken { get; set; }

    /// <summary>The TMDB API address; only Development and Testing may change it.</summary>
    public string BaseUrl { get; set; } = DefaultBaseUrl;
}

public sealed class TmdbCatalogProvider(
    HttpClient httpClient,
    IOptions<TmdbCatalogOptions> options,
    ILogger<TmdbCatalogProvider> logger,
    IMemoryCache? memoryCache = null,
    TimeProvider? clock = null) : ICatalogProvider, ICatalogGenreProvider, ICatalogDiscoveryProvider
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    private static readonly TimeSpan DiscoveryCacheDuration = TimeSpan.FromMinutes(10);

    public CatalogProvider Provider => CatalogProvider.Tmdb;

    public async Task<IReadOnlyList<CatalogGenre>> GetGenresAsync(
        CatalogContentType contentType,
        string language,
        CancellationToken cancellationToken)
    {
        var kind = contentType == CatalogContentType.Movie ? "movie" : "tv";
        using var response = await SendAsync(
            $"3/genre/{kind}/list?language={Uri.EscapeDataString(language)}",
            cancellationToken);
        response.EnsureSuccessStatusCodeOrThrow(Provider, logger, _clock);
        var result = await CatalogProviderHttp.ReadJsonAsync<TmdbGenreListResponse>(
            response,
            Provider,
            logger,
            cancellationToken);

        return result.Genres
            .Where(genre => genre.Id > 0 && !string.IsNullOrWhiteSpace(genre.Name))
            .Select(genre => new CatalogGenre(genre.Id, genre.Name!.Trim()))
            .ToArray();
    }

    public async Task<ProviderCatalogPage> SearchAsync(
        string query,
        CatalogContentType? contentType,
        int page,
        string language,
        CancellationToken cancellationToken)
    {
        var path = contentType switch
        {
            CatalogContentType.Movie => "3/search/movie",
            CatalogContentType.Series => "3/search/tv",
            _ => "3/search/multi",
        };
        var uri = $"{path}?query={Uri.EscapeDataString(query)}" +
            $"&include_adult=false&page={page}&language={Uri.EscapeDataString(language)}";
        using var response = await SendAsync(uri, cancellationToken);
        response.EnsureSuccessStatusCodeOrThrow(Provider, logger, _clock);

        var pageResult = await CatalogProviderHttp.ReadJsonAsync<TmdbPageResponse>(
            response,
            Provider,
            logger,
            cancellationToken);
        var items = pageResult.Results
            .Where(item => item.Id > 0 && !string.IsNullOrWhiteSpace(item.Title ?? item.Name))
            .Select(item => Map(item, contentType))
            .Where(item => item is not null)
            .Cast<ProviderCatalogTitle>()
            .ToArray();

        return new ProviderCatalogPage(
            items,
            Math.Max(1, pageResult.Page),
            Math.Max(1, pageResult.TotalPages),
            Math.Max(0, pageResult.TotalResults));
    }

    public async Task<ProviderCatalogPage> DiscoverAsync(
        CatalogContentType contentType,
        CatalogDiscoveryCategory category,
        IReadOnlyCollection<int> genreIds,
        int page,
        string language,
        CancellationToken cancellationToken)
    {
        var cacheKey = string.Join(
            ":",
            "tmdb-discovery",
            contentType.ToString(),
            category.ToString(),
            string.Join(",", genreIds.OrderBy(id => id)),
            page.ToString(CultureInfo.InvariantCulture),
            language);
        if (memoryCache is not null &&
            memoryCache.TryGetValue(cacheKey, out ProviderCatalogPage? cachedPage) &&
            cachedPage is not null)
        {
            return cachedPage;
        }

        var path = contentType == CatalogContentType.Movie ? "movie" : "tv";
        var dateField = contentType == CatalogContentType.Movie
            ? "primary_release_date"
            : "first_air_date";
        var sortOrder = category == CatalogDiscoveryCategory.Upcoming
            ? $"{dateField}.asc"
            : "popularity.desc";
        var query = new List<string>
        {
            "include_adult=false",
            $"language={Uri.EscapeDataString(language)}",
            $"page={page}",
            $"sort_by={sortOrder}",
        };
        if (category == CatalogDiscoveryCategory.Upcoming)
        {
            var today = DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);
            query.Add($"{dateField}.gte={today:yyyy-MM-dd}");
            query.Add($"{dateField}.lte={today.AddMonths(12):yyyy-MM-dd}");
        }

        if (genreIds.Count > 0)
        {
            query.Add($"with_genres={string.Join(",", genreIds.OrderBy(id => id))}");
        }

        using var response = await SendAsync(
            $"3/discover/{path}?{string.Join('&', query)}",
            cancellationToken);
        response.EnsureSuccessStatusCodeOrThrow(Provider, logger, _clock);
        var pageResult = await CatalogProviderHttp.ReadJsonAsync<TmdbPageResponse>(
            response,
            Provider,
            logger,
            cancellationToken);
        var items = pageResult.Results
            .Where(item => item.Id > 0 && !string.IsNullOrWhiteSpace(item.Title ?? item.Name))
            .Select(item => Map(item, contentType))
            .Where(item => item is not null)
            .Cast<ProviderCatalogTitle>()
            .ToArray();
        var result = new ProviderCatalogPage(
            items,
            Math.Max(1, pageResult.Page),
            Math.Max(1, pageResult.TotalPages),
            Math.Max(0, pageResult.TotalResults));

        memoryCache?.Set(
            cacheKey,
            result,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = DiscoveryCacheDuration,
                Size = 1,
            });
        return result;
    }

    public async Task<ProviderCatalogTitle?> GetDetailsAsync(
        CatalogContentType contentType,
        string externalId,
        string language,
        CancellationToken cancellationToken)
    {
        var id = ParseNumericId(externalId);
        var kind = contentType == CatalogContentType.Movie ? "movie" : "tv";
        using var response = await SendAsync(
            $"3/{kind}/{id}?language={Uri.EscapeDataString(language)}",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCodeOrThrow(Provider, logger, _clock);
        var details = await CatalogProviderHttp.ReadJsonAsync<TmdbTitleResponse>(
            response,
            Provider,
            logger,
            cancellationToken);
        return Map(details, contentType);
    }

    public async Task<ProviderCatalogSeason?> GetSeasonAsync(
        string externalSeriesId,
        int seasonNumber,
        string language,
        CancellationToken cancellationToken)
    {
        var id = ParseNumericId(externalSeriesId);
        using var response = await SendAsync(
            $"3/tv/{id}/season/{seasonNumber}?language={Uri.EscapeDataString(language)}",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCodeOrThrow(Provider, logger, _clock);
        var season = await CatalogProviderHttp.ReadJsonAsync<TmdbSeasonResponse>(
            response,
            Provider,
            logger,
            cancellationToken);
        return new ProviderCatalogSeason(
            EmptyToNull(season.Name),
            season.SeasonNumber,
            ParseDate(season.AirDate),
            season.Episodes
                .Where(episode => episode.Id > 0 && !string.IsNullOrWhiteSpace(episode.Name))
                .Select(episode => new ProviderCatalogEpisode(
                    episode.Id.ToString(CultureInfo.InvariantCulture),
                    episode.EpisodeNumber,
                    episode.Name!,
                    EmptyToNull(episode.Overview),
                    ParseDate(episode.AirDate),
                    episode.Runtime is > 0 ? episode.Runtime : null,
                    GetImageUrl(episode.StillPath, "w500")))
                .ToArray());
    }

    public async Task<IReadOnlyList<ProviderCatalogSeasonSummary>?> GetSeasonsAsync(
        string externalSeriesId,
        string language,
        CancellationToken cancellationToken)
    {
        var id = ParseNumericId(externalSeriesId);
        using var response = await SendAsync(
            $"3/tv/{id}?language={Uri.EscapeDataString(language)}",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCodeOrThrow(Provider, logger, _clock);
        var details = await CatalogProviderHttp.ReadJsonAsync<TmdbTitleResponse>(
            response,
            Provider,
            logger,
            cancellationToken);
        return details.Seasons
            .Where(season => season.SeasonNumber >= 0)
            .Select(season => new ProviderCatalogSeasonSummary(
                season.SeasonNumber,
                EmptyToNull(season.Name),
                ParseDate(season.AirDate)))
            .OrderBy(season => season.SeasonNumber)
            .ToArray();
    }

    private async Task<HttpResponseMessage> SendAsync(string relativeUri, CancellationToken cancellationToken)
    {
        var token = options.Value.AccessToken;
        if (string.IsNullOrWhiteSpace(token))
        {
            logger.LogError("Catalog provider {Provider} is not configured. Set Catalog:Tmdb:AccessToken on the server.", Provider);
            throw new CatalogProviderException(
                "catalog_provider_not_configured",
                "O catálogo não está configurado no servidor.",
                ExternalDependencyFailure.Unavailable);
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, relativeUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.ParseAdd("application/json");
        return await CatalogProviderHttp.SendAsync(
            httpClient,
            request,
            Provider,
            logger,
            cancellationToken);
    }
}
