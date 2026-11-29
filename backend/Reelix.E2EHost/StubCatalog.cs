using Reelix.Application.Catalog;

namespace Reelix.E2EHost;

/// <summary>
/// The catalog the E2E suite sees (spec 0021, R14; consumed by spec 0023). Fixed, fictional and
/// offline: two movies (900001, 900002) and one series (900101, one season with two episodes),
/// all from provider <c>tmdb</c>, without posters so no request leaves the machine.
/// Search returns the titles whose name or the word "e2e" matches the query; discovery returns
/// every title of the requested type for both categories.
/// </summary>
public sealed class StubCatalog : ICatalogProvider, ICatalogGenreProvider, ICatalogDiscoveryProvider
{
    public const string SearchTerm = "e2e";

    private static readonly CatalogGenre Drama = new(18, "Drama");
    private static readonly CatalogGenre ScienceFiction = new(878, "Ficção científica");
    private static readonly CatalogGenre SeriesScienceFiction = new(10765, "Ficção científica e fantasia");

    private static readonly ProviderCatalogTitle[] Titles =
    [
        new("900001", CatalogContentType.Movie, "Farol de Areia", "Sand Lighthouse",
            "Uma faroleira descobre que a costa muda de lugar a cada maré.",
            [Drama.Name], new DateOnly(2023, 3, 10), "pt", 104, null, null)
        {
            GenreIds = [Drama.Id],
        },
        new("900002", CatalogContentType.Movie, "Órbita Lenta", "Slow Orbit",
            "Dois astronautas tentam voltar para casa numa estação que perde altitude.",
            [ScienceFiction.Name], new DateOnly(2024, 8, 22), "pt", 118, null, null)
        {
            GenreIds = [ScienceFiction.Id],
        },
        new("900101", CatalogContentType.Series, "Cidade Submersa", "Sunken City",
            "Uma cidade inteira acorda debaixo d'água e precisa reaprender a viver.",
            [Drama.Name, SeriesScienceFiction.Name], new DateOnly(2024, 1, 5), "pt", 45, null, null)
        {
            GenreIds = [Drama.Id, SeriesScienceFiction.Id],
        },
    ];

    private static readonly ProviderCatalogSeason FirstSeason = new(
        "Temporada 1",
        1,
        new DateOnly(2024, 1, 5),
        [
            new ProviderCatalogEpisode("9001011", 1, "A Maré Alta", "A cidade amanhece submersa.", new DateOnly(2024, 1, 5), 45),
            new ProviderCatalogEpisode("9001012", 2, "Respirar Fundo", "Os moradores organizam o primeiro mercado.", new DateOnly(2024, 1, 12), 47),
        ]);

    public CatalogProvider Provider => CatalogProvider.Tmdb;

    public Task<ProviderCatalogPage> SearchAsync(
        string query,
        CatalogContentType? contentType,
        int page,
        string language,
        CancellationToken cancellationToken)
    {
        var term = query.Trim();
        var items = Titles
            .Where(title => contentType is null || title.ContentType == contentType)
            .Where(title =>
                term.Contains(SearchTerm, StringComparison.OrdinalIgnoreCase) ||
                title.Title.Contains(term, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        return Task.FromResult(Page(items, page));
    }

    public Task<ProviderCatalogTitle?> GetDetailsAsync(
        CatalogContentType contentType,
        string externalId,
        string language,
        CancellationToken cancellationToken) =>
        Task.FromResult(Titles.SingleOrDefault(title => title.ExternalId == externalId && title.ContentType == contentType));

    public Task<ProviderCatalogSeason?> GetSeasonAsync(
        string externalSeriesId,
        int seasonNumber,
        string language,
        CancellationToken cancellationToken) =>
        Task.FromResult(externalSeriesId == "900101" && seasonNumber == 1 ? FirstSeason : null);

    public Task<IReadOnlyList<ProviderCatalogSeasonSummary>?> GetSeasonsAsync(
        string externalSeriesId,
        string language,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ProviderCatalogSeasonSummary>?>(externalSeriesId == "900101"
            ? [new ProviderCatalogSeasonSummary(1, FirstSeason.Title, FirstSeason.ReleaseDate)]
            : null);

    public Task<IReadOnlyList<CatalogGenre>> GetGenresAsync(
        CatalogContentType contentType,
        string language,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CatalogGenre>>(contentType == CatalogContentType.Movie
            ? [Drama, ScienceFiction]
            : [Drama, SeriesScienceFiction]);

    public Task<ProviderCatalogPage> DiscoverAsync(
        CatalogContentType contentType,
        CatalogDiscoveryCategory category,
        IReadOnlyCollection<int> genreIds,
        int page,
        string language,
        CancellationToken cancellationToken)
    {
        var items = Titles
            .Where(title => title.ContentType == contentType)
            .Where(title => genreIds.Count == 0 || title.GenreIds.Any(genreIds.Contains))
            .ToArray();
        return Task.FromResult(Page(items, page));
    }

    private static ProviderCatalogPage Page(ProviderCatalogTitle[] items, int page) =>
        page == 1 ? new ProviderCatalogPage(items, 1, 1, items.Length) : new ProviderCatalogPage([], page, 1, items.Length);
}
