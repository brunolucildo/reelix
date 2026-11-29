using Reelix.Application.Authentication;
using Reelix.Application.Catalog;
using Reelix.Application.Lists;
using Reelix.Application.Tracking;
using Reelix.Application.Users;
using Reelix.Domain.Tracking;

namespace Reelix.UnitTests.Common;

/// <summary>
/// Test-only composition of the Catalog use cases of spec 0015, shaped like the removed
/// <c>CatalogService</c> so the tests written against it keep their assertions unchanged.
/// </summary>
internal sealed class CatalogFlows(
    IEnumerable<ICatalogProvider> providers,
    IExternalCatalogReferenceRepository references)
{
    private readonly CatalogProviders _providers = new(providers);
    private readonly CatalogReferenceService _references = new(references);

    public async Task<CatalogSearchPage> SearchAsync(
        CatalogProvider provider,
        string query,
        CatalogContentType? contentType,
        int page,
        string language,
        CancellationToken cancellationToken) =>
        (await new SearchCatalogUseCase(_providers, _references).ExecuteAsync(
            new SearchCatalogQuery(provider, query, contentType, page, language),
            cancellationToken)).Page;

    public async Task<CatalogDiscoveryPage> DiscoverAsync(
        CatalogProvider provider,
        CatalogContentType contentType,
        CatalogDiscoveryCategory category,
        IReadOnlyCollection<int> genreIds,
        int page,
        string language,
        CancellationToken cancellationToken) =>
        (await new DiscoverCatalogUseCase(_providers, _references).ExecuteAsync(
            new DiscoverCatalogQuery(provider, contentType, category, genreIds, page, language),
            cancellationToken)).Page;

    public async Task<CatalogTitle?> GetDetailsAsync(
        CatalogProvider provider,
        CatalogContentType contentType,
        string externalId,
        string language,
        CancellationToken cancellationToken) =>
        (await new GetCatalogTitleUseCase(_providers, _references).ExecuteAsync(
            new GetCatalogTitleQuery(provider, contentType, externalId, language),
            cancellationToken)).Title;

    public async Task<CatalogSeason?> GetSeasonAsync(
        CatalogProvider provider,
        string externalSeriesId,
        int seasonNumber,
        string language,
        CancellationToken cancellationToken) =>
        (await new GetCatalogSeasonUseCase(new CatalogSeasonReader(_providers, _references)).ExecuteAsync(
            new GetCatalogSeasonQuery(provider, externalSeriesId, seasonNumber, language),
            cancellationToken)).Season;
}

/// <summary>A fake that stands for every port the Tracking use cases read and write.</summary>
internal interface ITrackingTestStore : ITrackingRecordReader, ITrackingRecordWriter, ICatalogTitleExistence;

/// <summary>Test-only composition of the ten Tracking use cases, shaped like the removed <c>TrackingService</c>.</summary>
internal sealed class TrackingFlows(
    IUserAccountRepository accounts,
    ITrackingTestStore tracking,
    ICatalogSeriesSeasons catalog,
    TimeProvider clock)
{
    private readonly TrackedContent _content = new(tracking, catalog);

    public async Task<bool> IsMovieWatchedAsync(Guid subjectId, Guid titleId, CancellationToken cancellationToken) =>
        (await new GetMovieTrackingStatusUseCase(accounts, _content, tracking).ExecuteAsync(
            new GetMovieTrackingStatusQuery(subjectId, titleId),
            cancellationToken)).IsWatched;

    public async Task<TrackingHistoryEntry> MarkMovieAsync(
        Guid subjectId,
        Guid titleId,
        DateTimeOffset? watchedAt,
        CancellationToken cancellationToken) =>
        (await new MarkMovieWatchedUseCase(accounts, _content, tracking, clock).ExecuteAsync(
            new MarkMovieWatchedCommand(subjectId, titleId, watchedAt),
            cancellationToken)).Entry;

    public Task RemoveMovieAsync(Guid subjectId, Guid titleId, CancellationToken cancellationToken) =>
        new RemoveWatchedMovieUseCase(accounts, tracking, tracking).ExecuteAsync(
            new RemoveWatchedMovieCommand(subjectId, titleId),
            cancellationToken);

    public async Task<TrackingHistoryEntry> MarkEpisodeAsync(
        Guid subjectId,
        Guid seriesId,
        Guid episodeId,
        DateTimeOffset? watchedAt,
        CancellationToken cancellationToken) =>
        (await new MarkEpisodeWatchedUseCase(accounts, _content, tracking, tracking, clock).ExecuteAsync(
            new MarkEpisodeWatchedCommand(subjectId, seriesId, episodeId, watchedAt),
            cancellationToken)).Entry;

    public Task RemoveEpisodeAsync(
        Guid subjectId,
        Guid seriesId,
        Guid episodeId,
        CancellationToken cancellationToken) =>
        new RemoveWatchedEpisodeUseCase(accounts, tracking, tracking).ExecuteAsync(
            new RemoveWatchedEpisodeCommand(subjectId, seriesId, episodeId),
            cancellationToken);

    public async Task<TrackingPage<TrackingHistoryEntry>> GetHistoryAsync(
        Guid subjectId,
        TrackingItemType? type,
        int page,
        int pageSize,
        TrackingHistoryOrder order,
        CancellationToken cancellationToken) =>
        (await new GetWatchHistoryUseCase(accounts, tracking, new NoCatalogReferences()).ExecuteAsync(
            new GetWatchHistoryQuery(
                subjectId,
                type is { } itemType ? TrackingEntryTypes.From(itemType) : null,
                page,
                pageSize,
                order),
            cancellationToken)).History;

    public async Task<TrackingPage<TrackedSeries>> GetSeriesAsync(
        Guid subjectId,
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        (await new GetTrackedSeriesUseCase(accounts, tracking, new NoCatalogReferences()).ExecuteAsync(
            new GetTrackedSeriesQuery(subjectId, page, pageSize),
            cancellationToken)).Series;

    public async Task<SeriesProgress> GetSeriesProgressAsync(
        Guid subjectId,
        Guid seriesId,
        CancellationToken cancellationToken,
        CatalogProvider provider = CatalogProvider.Tmdb) =>
        (await new GetSeriesProgressUseCase(accounts, _content, tracking, clock).ExecuteAsync(
            new GetSeriesProgressQuery(subjectId, seriesId, provider),
            cancellationToken)).Progress;

    public async Task<SeasonProgress> GetSeasonProgressAsync(
        Guid subjectId,
        Guid seriesId,
        int seasonNumber,
        CatalogProvider provider,
        CancellationToken cancellationToken) =>
        (await new GetSeasonProgressUseCase(accounts, _content, tracking, clock).ExecuteAsync(
            new GetSeasonProgressQuery(subjectId, seriesId, seasonNumber, provider),
            cancellationToken)).Progress;

    public async Task<IReadOnlyList<PendingEpisode>> GetPendingEpisodesAsync(
        Guid subjectId,
        Guid seriesId,
        int seasonNumber,
        CatalogProvider provider,
        CancellationToken cancellationToken) =>
        (await new GetPendingEpisodesUseCase(accounts, _content, tracking, clock).ExecuteAsync(
            new GetPendingEpisodesQuery(subjectId, seriesId, seasonNumber, provider),
            cancellationToken)).Episodes;

    private sealed class NoCatalogReferences : ICatalogReferenceReader
    {
        public Task<IReadOnlyDictionary<Guid, CatalogReferenceInfo>> GetReferencesAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<Guid, CatalogReferenceInfo>>(
                new Dictionary<Guid, CatalogReferenceInfo>());

        public Task<string?> GetSeriesExternalIdAsync(
            Guid seriesId,
            CatalogProvider provider,
            CancellationToken cancellationToken) => Task.FromResult<string?>(null);

        public Task<IReadOnlyList<int>> GetKnownSeasonNumbersAsync(
            string provider,
            string externalSeriesId,
            CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<int>>([]);
    }
}

/// <summary>A fake that stands for every port the Lists use cases read and write.</summary>
internal interface IListsTestStore :
    IFavoriteTitles,
    IWatchlistTitles,
    ICustomLists,
    ICustomListTitles,
    ITitleRelationStatuses,
    ICatalogTitleExistence;

/// <summary>Test-only composition of the fifteen Lists use cases, shaped like the removed <c>UserListsService</c>.</summary>
internal sealed class ListsFlows(
    IUserAccountRepository accounts,
    IUserPreferencesProvisioner preferences,
    IListsTestStore lists)
{
    private readonly ListedTitles _titles = new(lists);

    public async Task<IReadOnlyList<TitleRelationStatus>> GetTitleStatusesAsync(
        Guid subjectId,
        IReadOnlyCollection<Guid> titleIds,
        CancellationToken cancellationToken) =>
        (await new GetTitleRelationStatusesUseCase(accounts, lists).ExecuteAsync(
            new GetTitleRelationStatusesQuery(subjectId, titleIds),
            cancellationToken)).Statuses;

    public async Task<PagedTitleList> GetFavoritesAsync(
        Guid subjectId,
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        (await new GetFavoritesUseCase(accounts, lists).ExecuteAsync(
            new GetFavoritesQuery(subjectId, page, pageSize),
            cancellationToken)).Favorites;

    public async Task<bool> AddFavoriteAsync(
        Guid subjectId,
        Guid titleId,
        CatalogContentType contentType,
        CancellationToken cancellationToken) =>
        (await new AddFavoriteUseCase(accounts, preferences, _titles, lists).ExecuteAsync(
            new AddFavoriteCommand(subjectId, titleId, contentType),
            cancellationToken)).Added;

    public async Task<bool> AddWatchlistTitleAsync(
        Guid subjectId,
        Guid titleId,
        CatalogContentType contentType,
        CancellationToken cancellationToken) =>
        (await new AddWatchlistTitleUseCase(accounts, _titles, lists).ExecuteAsync(
            new AddWatchlistTitleCommand(subjectId, titleId, contentType),
            cancellationToken)).Added;

    public async Task<CustomListData?> GetCustomListAsync(
        Guid subjectId,
        Guid listId,
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        (await new GetCustomListUseCase(accounts, lists).ExecuteAsync(
            new GetCustomListQuery(subjectId, listId, page, pageSize),
            cancellationToken)).List;

    public async Task<ListReorderResult> ReorderCustomListTitlesAsync(
        Guid subjectId,
        Guid listId,
        IReadOnlyList<Guid> titleIds,
        CancellationToken cancellationToken) =>
        (await new ReorderCustomListTitlesUseCase(accounts, lists).ExecuteAsync(
            new ReorderCustomListTitlesCommand(subjectId, listId, titleIds),
            cancellationToken)).Outcome;
}

/// <summary>The paginated Ratings read, through its use case (spec 0016), for the page limit baseline.</summary>
internal sealed class RatingsFlows(IUserAccountRepository accounts)
{
    public async Task<Reelix.Application.Ratings.OwnRatingsPage> GetOwnRatingsAsync(
        Guid subjectId,
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        (await new Reelix.Application.Ratings.GetOwnRatingsUseCase(accounts, null!, null!).ExecuteAsync(
            new Reelix.Application.Ratings.GetOwnRatingsQuery(subjectId, page, pageSize),
            cancellationToken)).Ratings;
}
