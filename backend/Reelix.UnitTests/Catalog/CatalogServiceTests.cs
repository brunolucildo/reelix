using Reelix.Application.Catalog;
using Reelix.UnitTests.Common;

namespace Reelix.UnitTests.Catalog;

public sealed class CatalogServiceTests
{
    [Fact]
    public async Task DiscoverAsync_MapsStableInternalIdsAndPreservesQueryMetadata()
    {
        var provider = new StubCatalogProvider();
        var references = new StubReferenceRepository();
        var service = new CatalogFlows([provider], references);

        var page = await service.DiscoverAsync(
            CatalogProvider.Tmdb,
            CatalogContentType.Movie,
            CatalogDiscoveryCategory.Popular,
            [28],
            1,
            "pt-BR",
            CancellationToken.None);

        var title = Assert.Single(page.Items);
        Assert.Equal(references.IdFor("11", CatalogReferenceType.Movie), title.Id);
        Assert.Equal("Popular title", title.Title);
        Assert.Equal(CatalogContentType.Movie, page.ContentType);
        Assert.Equal(CatalogDiscoveryCategory.Popular, page.Category);
        Assert.Equal(2, page.TotalPages);
        var metadata = Assert.Single(references.LastMetadataSnapshots);
        Assert.Equal(130, metadata.RuntimeMinutes);
        Assert.Equal([28, 12], metadata.GenreIds);
    }

    [Fact]
    public async Task GetSeason_AssignsStableInternalIdsToSeriesSeasonAndEpisodes()
    {
        var provider = new StubCatalogProvider();
        var references = new StubReferenceRepository();
        var service = new CatalogFlows([provider], references);

        var season = await service.GetSeasonAsync(
            CatalogProvider.Tmdb,
            "1396",
            1,
            "pt-BR",
            CancellationToken.None);

        Assert.NotNull(season);
        Assert.Equal(references.IdFor("1396", CatalogReferenceType.Series), season.SeriesId);
        Assert.Equal(
            references.IdFor("1396:1", CatalogReferenceType.Season),
            season.Id);
        var episode = Assert.Single(season.Episodes);
        Assert.Equal(
            references.IdFor("tt-episode-1", CatalogReferenceType.Episode),
            episode.Id);
        Assert.Contains(
            new CatalogReferenceKey("1396:1", CatalogReferenceType.Season),
            references.LastRequestedReferences);
        Assert.Equal(season.SeriesId, references.LinkedSeriesId);
        Assert.Equal(episode.Id, Assert.Single(references.LinkedEpisodeIds));
    }

    private sealed class StubCatalogProvider : ICatalogProvider, ICatalogDiscoveryProvider
    {
        public CatalogProvider Provider => CatalogProvider.Tmdb;

        public Task<ProviderCatalogPage> DiscoverAsync(
            CatalogContentType contentType,
            CatalogDiscoveryCategory category,
            IReadOnlyCollection<int> genreIds,
            int page,
            string language,
            CancellationToken cancellationToken) =>
            Task.FromResult(new ProviderCatalogPage(
                [
                    new ProviderCatalogTitle(
                        "11",
                        contentType,
                        "Popular title",
                        null,
                        null,
                        [],
                        null,
                        null,
                        null,
                        null,
                        null)
                    {
                        RuntimeMinutes = 130,
                        GenreIds = [28, 12],
                    },
                ],
                page,
                2,
                21));

        public Task<ProviderCatalogPage> SearchAsync(
            string query,
            CatalogContentType? contentType,
            int page,
            string language,
            CancellationToken cancellationToken) =>
            Task.FromResult(new ProviderCatalogPage([], page, 0, 0));

        public Task<ProviderCatalogTitle?> GetDetailsAsync(
            CatalogContentType contentType,
            string externalId,
            string language,
            CancellationToken cancellationToken) =>
            Task.FromResult<ProviderCatalogTitle?>(null);

        public Task<ProviderCatalogSeason?> GetSeasonAsync(
            string externalSeriesId,
            int seasonNumber,
            string language,
            CancellationToken cancellationToken) =>
            Task.FromResult<ProviderCatalogSeason?>(
                new ProviderCatalogSeason(
                    "Season 1",
                    1,
                    new DateOnly(2008, 1, 20),
                    [
                        new ProviderCatalogEpisode(
                            "tt-episode-1",
                            1,
                            "Pilot",
                            null,
                            new DateOnly(2008, 1, 20),
                            null),
                    ]));

        public Task<IReadOnlyList<ProviderCatalogSeasonSummary>?> GetSeasonsAsync(
            string externalSeriesId,
            string language,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ProviderCatalogSeasonSummary>?>(
            [
                new ProviderCatalogSeasonSummary(1, "Season 1", new DateOnly(2008, 1, 20)),
            ]);
    }

    private sealed class StubReferenceRepository : IExternalCatalogReferenceRepository
    {
        private readonly Dictionary<CatalogReferenceKey, Guid> _ids = [];

        public IReadOnlyCollection<CatalogReferenceKey> LastRequestedReferences { get; private set; } = [];

        public IReadOnlyCollection<CatalogMetadataSnapshot> LastMetadataSnapshots { get; private set; } = [];

        public Guid? LinkedSeriesId { get; private set; }

        public IReadOnlyCollection<Guid> LinkedEpisodeIds { get; private set; } = [];

        public Guid IdFor(string externalId, CatalogReferenceType type) =>
            _ids[new CatalogReferenceKey(externalId, type)];

        public Task<IReadOnlyDictionary<CatalogReferenceKey, Guid>> GetOrCreateIdsAsync(
            CatalogProvider provider,
            IReadOnlyCollection<CatalogReferenceKey> references,
            CancellationToken cancellationToken)
        {
            LastRequestedReferences = references;
            foreach (var reference in references)
            {
                _ids.TryAdd(reference, Guid.NewGuid());
            }

            return Task.FromResult<IReadOnlyDictionary<CatalogReferenceKey, Guid>>(
                references.ToDictionary(reference => reference, reference => _ids[reference]));
        }

        public Task UpdateMetadataAsync(
            CatalogProvider provider,
            IReadOnlyCollection<CatalogMetadataSnapshot> snapshots,
            CancellationToken cancellationToken)
        {
            LastMetadataSnapshots = snapshots;
            return Task.CompletedTask;
        }

        public Task LinkEpisodesToSeriesAsync(
            Guid seriesId,
            IReadOnlyCollection<Guid> episodeIds,
            CancellationToken cancellationToken)
        {
            LinkedSeriesId = seriesId;
            LinkedEpisodeIds = episodeIds;
            return Task.CompletedTask;
        }
    }
}
