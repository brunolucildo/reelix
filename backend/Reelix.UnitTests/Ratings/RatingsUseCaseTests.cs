using Reelix.Application.Authentication;
using Reelix.Application.Catalog;
using Reelix.Application.Ratings;
using Reelix.Application.Tracking;
using Reelix.Domain.Ratings;
using Reelix.Domain.Users;
using Reelix.UnitTests.Common;

namespace Reelix.UnitTests.Ratings;

/// <summary>
/// The Ratings use cases (spec 0016) without a database. Migrated from the tests of the former
/// <c>RatingsCommentsService</c>, with the same assertions.
/// </summary>
public sealed class RatingsUseCaseTests
{
    [Fact]
    public async Task OwnRatings_ResolveAccountAndValidatePagination()
    {
        var subject = Guid.NewGuid();
        var accounts = new FakeAccounts(subject);
        var ratings = new FakeRatingStore();
        var useCase = new GetOwnRatingsUseCase(accounts, ratings, new FakeCatalog());
        var page = (await useCase.ExecuteAsync(new GetOwnRatingsQuery(subject, 2, 10), CancellationToken.None)).Ratings;
        Assert.Equal(accounts.Account.Id, ratings.RatingsAccountId);
        Assert.Equal(2, page.Page);
        Assert.Equal(10, page.PageSize);
        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(new GetOwnRatingsQuery(subject, 0, 10), CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(new GetOwnRatingsQuery(subject, 1, 51), CancellationToken.None));
    }

    [Fact]
    public async Task UpsertRating_UsesResolvedAccountAndStoresItsAudience()
    {
        var subject = Guid.NewGuid();
        var accounts = new FakeAccounts(subject);
        var ratings = new FakeRatingStore();
        var useCase = Upsert(accounts, ratings, new FakeCatalog { TargetExists = true });

        var result = (await useCase.ExecuteAsync(
            new UpsertRatingCommand(subject, Guid.NewGuid(), RatingTargetType.Movie, 0, RatingAudience.Public, null),
            CancellationToken.None)).Summary;

        Assert.Equal(accounts.Account.Id, ratings.SavedRating!.AccountId);
        Assert.NotEqual(subject, ratings.SavedRating.AccountId);
        Assert.Equal(0, ratings.SavedRating.Value);
        Assert.Equal(ReviewAudience.Public, ratings.SavedRating.Audience);
        Assert.Equal(0, result.PublicCount);
    }

    [Fact]
    public async Task UpsertRating_RejectsInvalidScoreBeforePersisting()
    {
        var subject = Guid.NewGuid();
        var ratings = new FakeRatingStore();
        var useCase = Upsert(new FakeAccounts(subject), ratings, new FakeCatalog { TargetExists = true });

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            useCase.ExecuteAsync(
                new UpsertRatingCommand(subject, Guid.NewGuid(), RatingTargetType.Movie, 5.5m, RatingAudience.Public, null),
                CancellationToken.None));

        Assert.Null(ratings.SavedRating);
    }

    [Fact]
    public async Task UpsertEpisodeRating_RequiresEpisodeToBeTracked()
    {
        var subject = Guid.NewGuid();
        var ratings = new FakeRatingStore();
        var useCase = Upsert(
            new FakeAccounts(subject),
            ratings,
            new FakeCatalog { TargetExists = true, EpisodeBelongsToSeries = true },
            episodeIsTracked: false);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            useCase.ExecuteAsync(
                new UpsertRatingCommand(subject, Guid.NewGuid(), RatingTargetType.Episode, 4, RatingAudience.Private, Guid.NewGuid()),
                CancellationToken.None));

        Assert.Null(ratings.SavedRating);
    }

    [Fact]
    public async Task EpisodeComment_RejectsAnEpisodeLinkedToAnotherSeries()
    {
        var subject = Guid.NewGuid();
        var comments = new FakeCommentStore();
        var useCase = Create(
            new FakeAccounts(subject),
            comments,
            new FakeCatalog { TargetExists = true, EpisodeBelongsToSeries = false });

        await Assert.ThrowsAsync<ArgumentException>(() =>
            useCase.ExecuteAsync(
                new CreateCommentCommand(
                    subject,
                    Guid.NewGuid(),
                    RatingTargetType.Episode,
                    "Episode comment",
                    false,
                    RatingAudience.Public,
                    false,
                    Guid.NewGuid()),
                CancellationToken.None));

        Assert.Null(comments.SavedComment);
    }

    [Fact]
    public async Task CreateComment_DoesNotQueueExternalAnalysisWithoutServerConfiguration()
    {
        var subject = Guid.NewGuid();
        var comments = new FakeCommentStore();
        var useCase = Create(
            new FakeAccounts(subject),
            comments,
            new FakeCatalog { TargetExists = true },
            analysisEnabled: false);

        var result = (await useCase.ExecuteAsync(
            new CreateCommentCommand(
                subject,
                Guid.NewGuid(),
                RatingTargetType.Movie,
                "Spoiler analysis was not requested externally.",
                false,
                RatingAudience.Private,
                RequestAutomatedAnalysis: true,
                SeriesId: null),
            CancellationToken.None)).Comment;

        Assert.NotNull(comments.SavedComment);
        Assert.False(comments.SavedComment.AutomatedAnalysisRequested);
        Assert.Equal(CommentModerationState.Published, result.ModerationStatus);
        Assert.Equal(RatingAudience.Private, result.Audience);
    }

    [Fact]
    public async Task DeleteRating_UsesResolvedInternalAccountId()
    {
        var subject = Guid.NewGuid();
        var accounts = new FakeAccounts(subject);
        var ratings = new FakeRatingStore();
        var useCase = new DeleteRatingUseCase(accounts, ratings);

        await useCase.ExecuteAsync(
            new DeleteRatingCommand(subject, Guid.NewGuid(), RatingTargetType.Movie),
            CancellationToken.None);

        Assert.Equal(accounts.Account.Id, ratings.DeletedRatingAccountId);
        Assert.NotEqual(subject, ratings.DeletedRatingAccountId);
        Assert.Equal(ReviewTargetType.Movie, ratings.DeletedRatingTargetType);
    }

    private static UpsertRatingUseCase Upsert(
        FakeAccounts accounts,
        FakeRatingStore ratings,
        FakeCatalog catalog,
        bool episodeIsTracked = true) =>
        new(accounts, new ReviewTargets(catalog), new FakeEpisodeTrackingLookup(episodeIsTracked),
            ratings, FixedTimeProvider.AtDefault());

    private static CreateCommentUseCase Create(
        FakeAccounts accounts,
        FakeCommentStore comments,
        FakeCatalog catalog,
        bool analysisEnabled = false) =>
        new(accounts, new ReviewTargets(catalog), comments,
            new FakeModerationConfiguration(analysisEnabled), FixedTimeProvider.AtDefault());

    private sealed class FakeEpisodeTrackingLookup(bool isTracked) : IEpisodeTrackingLookup
    {
        public Task<bool> IsEpisodeTrackedAsync(
            Guid accountId,
            Guid episodeId,
            CancellationToken cancellationToken) =>
            Task.FromResult(isTracked);
    }

    private sealed class FakeAccounts(Guid subject) : IUserAccountRepository
    {
        public UserAccount Account { get; } = UserAccount.Create(subject, FixedTimeProvider.DefaultNow);

        public async Task<UserAccount?> FindAsync(
            Guid supabaseUserId,
            CancellationToken cancellationToken) =>
            await EnsureAsync(supabaseUserId, cancellationToken);

        public Task<UserAccount> EnsureAsync(Guid supabaseUserId, CancellationToken cancellationToken) =>
            Task.FromResult(supabaseUserId == subject
                ? Account
                : throw new InvalidOperationException("Unexpected authenticated subject."));
    }

    private sealed class FakeModerationConfiguration(bool isEnabled)
        : ICommentModerationConfiguration
    {
        public bool IsEnabled => isEnabled;
    }

    private sealed class FakeCatalog : ICatalogTitleExistence, ICatalogReferenceReader
    {
        public bool TargetExists { get; init; }

        public bool EpisodeBelongsToSeries { get; init; }

        public Task<bool> ExistsAsync(Guid id, CatalogReferenceType type, CancellationToken cancellationToken) =>
            Task.FromResult(TargetExists);

        public Task<bool> AllExistAsync(IReadOnlyCollection<Guid> ids, CatalogReferenceType type, CancellationToken cancellationToken) =>
            Task.FromResult(TargetExists);

        public Task<bool> EpisodeBelongsToSeriesAsync(Guid episodeId, Guid seriesId, CancellationToken cancellationToken) =>
            Task.FromResult(EpisodeBelongsToSeries);

        public Task<IReadOnlyDictionary<Guid, CatalogReferenceInfo>> GetReferencesAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<Guid, CatalogReferenceInfo>>(new Dictionary<Guid, CatalogReferenceInfo>());

        public Task<string?> GetSeriesExternalIdAsync(Guid seriesId, CatalogProvider provider, CancellationToken cancellationToken) =>
            Task.FromResult<string?>(null);

        public Task<IReadOnlyList<int>> GetKnownSeasonNumbersAsync(string provider, string externalSeriesId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<int>>([]);
    }

    private sealed class FakeRatingStore : IRatingStore
    {
        public Guid? RatingsAccountId { get; private set; }

        public UserRating? SavedRating { get; private set; }

        public Guid? DeletedRatingAccountId { get; private set; }

        public ReviewTargetType? DeletedRatingTargetType { get; private set; }

        public Task<StoredPage<StoredRating>> GetOwnPageAsync(Guid accountId, int page, int pageSize, CancellationToken cancellationToken)
        {
            RatingsAccountId = accountId;
            return Task.FromResult(new StoredPage<StoredRating>([], 0));
        }

        public Task<RatingStatistics> GetStatisticsAsync(
            Guid viewerAccountId,
            Guid targetId,
            ReviewTargetType targetType,
            CancellationToken cancellationToken) =>
            Task.FromResult(new RatingStatistics(null, 0, null));

        public Task UpsertAsync(UserRating rating, CancellationToken cancellationToken)
        {
            SavedRating = rating;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(
            Guid accountId,
            Guid targetId,
            ReviewTargetType targetType,
            CancellationToken cancellationToken)
        {
            DeletedRatingAccountId = accountId;
            DeletedRatingTargetType = targetType;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCommentStore : ICommentStore
    {
        public UserComment? SavedComment { get; private set; }

        public Task AddAsync(UserComment comment, CancellationToken cancellationToken)
        {
            SavedComment = comment;
            return Task.CompletedTask;
        }

        public Task<UserComment?> FindOwnAsync(Guid accountId, Guid commentId, CancellationToken cancellationToken) =>
            Task.FromResult<UserComment?>(null);

        public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<bool> DeleteOwnAsync(Guid accountId, Guid commentId, CancellationToken cancellationToken) =>
            Task.FromResult(false);
    }
}
