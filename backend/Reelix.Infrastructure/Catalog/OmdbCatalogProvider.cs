using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Reelix.Application.Catalog;
using Reelix.Application.Errors;

using static Reelix.Infrastructure.Catalog.OmdbMapping;
namespace Reelix.Infrastructure.Catalog;

public sealed class OmdbCatalogOptions
{
    public const string SectionName = "Catalog:Omdb";

    public const string DefaultBaseUrl = "https://www.omdbapi.com/";

    public string? ApiKey { get; set; }

    /// <summary>The OMDb API address; only Development and Testing may change it.</summary>
    public string BaseUrl { get; set; } = DefaultBaseUrl;
}

public sealed class OmdbCatalogProvider(
    HttpClient httpClient,
    IOptions<OmdbCatalogOptions> options,
    ILogger<OmdbCatalogProvider> logger,
    TimeProvider? clock = null) : ICatalogProvider
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public CatalogProvider Provider => CatalogProvider.Omdb;

    public async Task<ProviderCatalogPage> SearchAsync(
        string query,
        CatalogContentType? contentType,
        int page,
        string language,
        CancellationToken cancellationToken)
    {
        _ = language;
        var parameters = new Dictionary<string, string>
        {
            ["s"] = query,
            ["page"] = page.ToString(CultureInfo.InvariantCulture),
        };
        if (contentType is not null)
        {
            parameters["type"] = ToOmdbType(contentType.Value);
        }

        using var response = await SendAsync(parameters, cancellationToken);
        response.EnsureSuccessStatusCodeOrThrow(Provider, logger, _clock);
        var result = await CatalogProviderHttp.ReadJsonAsync<OmdbResponse>(
            response,
            Provider,
            logger,
            cancellationToken);
        if (!IsSuccessful(result.Response))
        {
            ThrowOmdbError(result.Error, searchRequest: true);
        }

        var items = result.Search
            .Where(item =>
                !string.IsNullOrWhiteSpace(item.ImdbId) &&
                !string.IsNullOrWhiteSpace(item.Title) &&
                TryParseOmdbType(item.Type, out _))
            .Select(item =>
            {
                TryParseOmdbType(item.Type, out var type);
                return new ProviderCatalogTitle(
                    item.ImdbId!,
                    type,
                    item.Title!,
                    null,
                    null,
                    [],
                    ParseDate(item.Year),
                    null,
                    null,
                    null,
                    null);
            })
            .ToArray();
        var totalResults = ParsePositiveInt(result.TotalResults);

        return new ProviderCatalogPage(
            items,
            page,
            Math.Max(1, (int)Math.Ceiling(totalResults / 10d)),
            totalResults);
    }

    public async Task<ProviderCatalogTitle?> GetDetailsAsync(
        CatalogContentType contentType,
        string externalId,
        string language,
        CancellationToken cancellationToken)
    {
        _ = language;
        using var response = await SendAsync(
            new Dictionary<string, string>
            {
                ["i"] = externalId,
                ["plot"] = "full",
            },
            cancellationToken);
        response.EnsureSuccessStatusCodeOrThrow(Provider, logger, _clock);
        var result = await CatalogProviderHttp.ReadJsonAsync<OmdbResponse>(
            response,
            Provider,
            logger,
            cancellationToken);
        if (!IsSuccessful(result.Response))
        {
            ThrowOmdbError(result.Error, searchRequest: false);
        }

        if (string.IsNullOrWhiteSpace(result.ImdbId) ||
            string.IsNullOrWhiteSpace(result.Title) ||
            !TryParseOmdbType(result.Type, out var actualType) ||
            actualType != contentType)
        {
            return null;
        }

        return new ProviderCatalogTitle(
            result.ImdbId,
            actualType,
            result.Title,
            null,
            ParseValue(result.Plot),
            ParseGenres(result.Genre),
            ParseDate(result.Released),
            null,
            ParseRuntime(result.Runtime),
            null,
            null);
    }

    public async Task<ProviderCatalogSeason?> GetSeasonAsync(
        string externalSeriesId,
        int seasonNumber,
        string language,
        CancellationToken cancellationToken)
    {
        _ = language;
        using var response = await SendAsync(
            new Dictionary<string, string>
            {
                ["i"] = externalSeriesId,
                ["Season"] = seasonNumber.ToString(CultureInfo.InvariantCulture),
            },
            cancellationToken);
        response.EnsureSuccessStatusCodeOrThrow(Provider, logger, _clock);
        var result = await CatalogProviderHttp.ReadJsonAsync<OmdbResponse>(
            response,
            Provider,
            logger,
            cancellationToken);
        if (!IsSuccessful(result.Response))
        {
            ThrowOmdbError(result.Error, searchRequest: false);
        }

        return new ProviderCatalogSeason(
            ParseValue(result.Title),
            ParseNonNegativeInt(result.Season) ?? seasonNumber,
            ParseDate(result.Released),
            result.Episodes
                .Where(episode =>
                    !string.IsNullOrWhiteSpace(episode.ImdbId) &&
                    !string.IsNullOrWhiteSpace(episode.Title))
                .Select(episode => new ProviderCatalogEpisode(
                    episode.ImdbId!,
                    ParseOptionalPositiveInt(episode.Episode),
                    episode.Title!,
                    null,
                    ParseDate(episode.Released),
                    null))
                .ToArray());
    }

    public async Task<IReadOnlyList<ProviderCatalogSeasonSummary>?> GetSeasonsAsync(
        string externalSeriesId,
        string language,
        CancellationToken cancellationToken)
    {
        _ = language;
        using var response = await SendAsync(
            new Dictionary<string, string>
            {
                ["i"] = externalSeriesId,
                ["plot"] = "short",
            },
            cancellationToken);
        response.EnsureSuccessStatusCodeOrThrow(Provider, logger, _clock);
        var result = await CatalogProviderHttp.ReadJsonAsync<OmdbResponse>(
            response,
            Provider,
            logger,
            cancellationToken);
        if (!IsSuccessful(result.Response))
        {
            ThrowOmdbError(result.Error, searchRequest: false);
        }

        if (!TryParseOmdbType(result.Type, out var type) || type != CatalogContentType.Series)
        {
            return null;
        }

        var totalSeasons = ParseNonNegativeInt(result.TotalSeasons);
        return totalSeasons is null
            ? []
            : Enumerable.Range(1, totalSeasons.Value)
                .Select(number => new ProviderCatalogSeasonSummary(number, null, null))
                .ToArray();
    }

    private async Task<HttpResponseMessage> SendAsync(
        IReadOnlyDictionary<string, string> parameters,
        CancellationToken cancellationToken)
    {
        var apiKey = options.Value.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogError("Catalog provider {Provider} is not configured. Set Catalog:Omdb:ApiKey on the server.", Provider);
            throw new CatalogProviderException(
                "catalog_provider_not_configured",
                "O catálogo não está configurado no servidor.",
                ExternalDependencyFailure.Unavailable);
        }

        var query = new Dictionary<string, string>(parameters)
        {
            ["apikey"] = apiKey,
        };
        var queryString = string.Join(
            "&",
            query.Select(parameter =>
                $"{Uri.EscapeDataString(parameter.Key)}={Uri.EscapeDataString(parameter.Value)}"));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"?{queryString}");
        request.Headers.Accept.ParseAdd("application/json");
        return await CatalogProviderHttp.SendAsync(
            httpClient,
            request,
            Provider,
            logger,
            cancellationToken);
    }

    private void ThrowOmdbError(string? error, bool searchRequest)
    {
        var normalizedError = error?.Trim() ?? "The provider returned an unsuccessful response.";
        if (normalizedError.Contains("request limit", StringComparison.OrdinalIgnoreCase) ||
            normalizedError.Contains("too many requests", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Catalog provider {Provider} rate limit was reached.", Provider);
            throw new CatalogProviderException(
                "catalog_provider_rate_limited",
                "Muitas consultas ao catálogo em pouco tempo. Tente novamente mais tarde.",
                ExternalDependencyFailure.RateLimited);
        }

        if (normalizedError.Contains("invalid api key", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogError("Catalog provider {Provider} rejected its configured credentials.", Provider);
            throw new CatalogProviderException(
                "catalog_provider_configuration_error",
                "O catálogo está indisponível por um problema de configuração do servidor.",
                ExternalDependencyFailure.Unavailable);
        }

        if (normalizedError.Contains("not found", StringComparison.OrdinalIgnoreCase))
        {
            if (searchRequest)
            {
                return;
            }

            throw new CatalogProviderException(
                "catalog_title_not_found",
                "O título solicitado não foi encontrado.",
                ExternalDependencyFailure.NotFound);
        }

        logger.LogWarning("Catalog provider {Provider} returned an unsuccessful API response.", Provider);
        throw new CatalogProviderException(
            "catalog_provider_bad_response",
            "O catálogo não conseguiu concluir a solicitação.",
            ExternalDependencyFailure.BadResponse);
    }
}
