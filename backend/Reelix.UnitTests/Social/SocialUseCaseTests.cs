using Reelix.Application.Authentication;
using Reelix.Application.Catalog;
using Reelix.Application.Common;
using Reelix.Application.Lists;
using Reelix.Application.Ratings;
using Reelix.Application.Social;
using Reelix.Application.Tracking;
using Reelix.Application.Users;
using Reelix.Domain.Social;
using Reelix.Domain.Users;
using Reelix.UnitTests.Common;

namespace Reelix.UnitTests.Social;

/// <summary>
/// The Social use cases (spec 0016) without a database. Migrated from the tests of the former
/// <c>SocialService</c>, with the same assertions on who may answer, which event is written and
/// what a friend profile exposes.
/// </summary>
public sealed class SocialUseCaseTests
{
    [Fact]
    public async Task RespondToRequest_ReturnsNotFoundForAnAccountOutsideTheRelationship()
    {
        var caller = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);
        var relationship = FriendRelationship.Create(Guid.NewGuid(), Guid.NewGuid(), FixedTimeProvider.DefaultNow);
        var store = new TestRelationshipStore(relationship);
        var useCase = new AcceptFriendRequestUseCase(new TestAccountRepository(caller), store, FixedTimeProvider.AtDefault());

        var result = await useCase.ExecuteAsync(
            new AcceptFriendRequestCommand(caller.SupabaseUserId, relationship.Id),
            CancellationToken.None);

        Assert.Null(result.Relationship);
        Assert.False(store.SaveWasCalled);
        Assert.Equal(FriendRelationshipStatus.Pending, relationship.Status);
    }

    [Fact]
    public async Task RespondToRequest_PersistsAcceptanceEventOnlyForRecipientAction()
    {
        var requester = Guid.NewGuid();
        var recipient = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);
        var relationship = FriendRelationship.Create(requester, recipient.Id, FixedTimeProvider.DefaultNow);
        var store = new TestRelationshipStore(relationship);
        var useCase = new AcceptFriendRequestUseCase(new TestAccountRepository(recipient), store, FixedTimeProvider.AtDefault());

        var result = await useCase.ExecuteAsync(
            new AcceptFriendRequestCommand(recipient.SupabaseUserId, relationship.Id),
            CancellationToken.None);

        Assert.Equal(new FriendshipAction(relationship.Id, FriendshipStatus.Accepted), result.Relationship);
        Assert.Equal(FriendRelationshipStatus.Accepted, relationship.Status);
        Assert.True(store.SaveWasCalled);
        Assert.Equal(SocialEventType.FriendAccepted, store.SavedEvent!.EventType);
        Assert.Equal(recipient.Id, store.SavedEvent.ActorAccountId);
        Assert.Equal(requester, store.SavedEvent.RecipientAccountId);
    }

    [Fact]
    public async Task DecliningWritesNoEvent()
    {
        var recipient = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);
        var relationship = FriendRelationship.Create(Guid.NewGuid(), recipient.Id, FixedTimeProvider.DefaultNow);
        var store = new TestRelationshipStore(relationship);
        var useCase = new DeclineFriendRequestUseCase(new TestAccountRepository(recipient), store, FixedTimeProvider.AtDefault());

        await useCase.ExecuteAsync(new DeclineFriendRequestCommand(recipient.SupabaseUserId, relationship.Id), CancellationToken.None);

        Assert.True(store.SaveWasCalled);
        Assert.Null(store.SavedEvent);
        Assert.Equal(FriendRelationshipStatus.Declined, relationship.Status);
    }

    [Theory]
    [InlineData("Movie", "movie")]
    [InlineData("Series", "series")]
    [InlineData("movie", "movie")]
    [InlineData("series", "series")]
    public async Task GetFriendProfile_ReturnsFavoriteContentTypesInTheApiFormat(
        string storedContentType,
        string expectedContentType)
    {
        var caller = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);
        var friendAccountId = Guid.NewGuid();
        var titleId = Guid.NewGuid();
        var world = new TestWorld(caller, friendAccountId, FriendRelationshipStatus.Accepted)
        {
            Card = Card(friendAccountId, favoritesShared: true),
            Favorites = [new FavoriteTitleEntry(titleId, storedContentType)],
        };

        var result = (await world.ProfileUseCase().ExecuteAsync(
            new GetFriendProfileQuery(caller.SupabaseUserId, friendAccountId),
            CancellationToken.None)).Profile;

        Assert.NotNull(result);
        Assert.Equal(friendAccountId, result.AccountId);
        Assert.Null(result.Biography);
        Assert.Equal(new SharedFavorite(titleId, expectedContentType, "tmdb", "123"), Assert.Single(result.Favorites));
    }

    [Fact]
    public async Task GetFriendProfile_PreservesAnUnavailableProfile()
    {
        var caller = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);
        var friendAccountId = Guid.NewGuid();
        var world = new TestWorld(caller, friendAccountId, FriendRelationshipStatus.Pending);

        var result = await world.ProfileUseCase().ExecuteAsync(
            new GetFriendProfileQuery(caller.SupabaseUserId, friendAccountId),
            CancellationToken.None);

        Assert.Null(result.Profile);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(FriendRelationshipStatus.Pending, true)]
    [InlineData(FriendRelationshipStatus.Declined, true)]
    [InlineData(FriendRelationshipStatus.Cancelled, true)]
    [InlineData(FriendRelationshipStatus.Removed, true)]
    [InlineData(FriendRelationshipStatus.Accepted, false)]
    public async Task GetFriendProfile_DoesNotExposeFavoritesWithoutFriendshipAndConsent(
        FriendRelationshipStatus? status,
        bool shared)
    {
        var caller = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);
        var friendAccountId = Guid.NewGuid();
        var world = new TestWorld(caller, friendAccountId, status)
        {
            Card = Card(friendAccountId, favoritesShared: shared, historyShared: shared, ratingsShared: shared, isPublic: true),
            Favorites = [new FavoriteTitleEntry(Guid.NewGuid(), "Movie")],
        };

        var result = (await world.ProfileUseCase().ExecuteAsync(
            new GetFriendProfileQuery(caller.SupabaseUserId, friendAccountId),
            CancellationToken.None)).Profile;

        Assert.NotNull(result);
        Assert.Empty(result.Favorites);
        Assert.False(result.FavoritesShared);
        if (status != FriendRelationshipStatus.Accepted)
        {
            Assert.False(result.WatchHistoryShared);
            Assert.False(result.RatingsShared);
        }
    }

    [Fact]
    public async Task GetActivityFeed_UsesTheResolvedCallerAndRequestedAuthor()
    {
        var caller = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);
        var friendAccountId = Guid.NewGuid();
        var otherFriendId = Guid.NewGuid();
        var world = new TestWorld(caller, friendAccountId, FriendRelationshipStatus.Accepted)
        {
            FriendIds = [friendAccountId, otherFriendId],
        };
        var useCase = new GetFriendActivitiesUseCase(new TestAccountRepository(caller), world.Timeline());

        var result = (await useCase.ExecuteAsync(
            new GetFriendActivitiesQuery(caller.SupabaseUserId, friendAccountId, null),
            CancellationToken.None)).Activities;

        Assert.Equal(caller.Id, world.ActivityCallerId);
        Assert.Equal([friendAccountId], world.RequestedCards);
        Assert.Empty(result.Items);
        Assert.Null(result.NextCursor);
    }

    private static ProfileCard Card(
        Guid accountId,
        bool favoritesShared = false,
        bool historyShared = false,
        bool ratingsShared = false,
        bool isPublic = false) =>
        new(
            accountId,
            "Amigo",
            "Bio",
            null,
            isPublic,
            IsDiscoverable: true,
            new SharingWindow(historyShared, FixedTimeProvider.DefaultNow),
            favoritesShared,
            new SharingWindow(ratingsShared, FixedTimeProvider.DefaultNow));

    private sealed class TestAccountRepository(UserAccount account) : IUserAccountRepository
    {
        public async Task<UserAccount?> FindAsync(
            Guid supabaseUserId,
            CancellationToken cancellationToken) =>
            await EnsureAsync(supabaseUserId, cancellationToken);

        public Task<UserAccount> EnsureAsync(
            Guid supabaseUserId,
            CancellationToken cancellationToken) =>
            Task.FromResult(account);
    }

    private sealed class TestRelationshipStore(FriendRelationship relationship) : IFriendRelationshipStore
    {
        public bool SaveWasCalled { get; private set; }

        public SocialEvent? SavedEvent { get; private set; }

        public Task<FriendRelationship?> FindAsync(Guid relationshipId, CancellationToken cancellationToken) =>
            Task.FromResult<FriendRelationship?>(relationship.Id == relationshipId ? relationship : null);

        public Task<FriendRelationship?> FindBetweenAsync(Guid firstAccountId, Guid secondAccountId, CancellationToken cancellationToken) =>
            Task.FromResult<FriendRelationship?>(null);

        public Task SaveRequestAsync(FriendRelationship request, bool isNew, SocialEvent requested, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task SaveTransitionAsync(FriendRelationship changed, SocialEvent? socialEvent, CancellationToken cancellationToken)
        {
            SaveWasCalled = true;
            SavedEvent = socialEvent;
            return Task.CompletedTask;
        }
    }

    /// <summary>One caller, one other account and the relationship between them, behind every read port.</summary>
    private sealed class TestWorld(UserAccount caller, Guid friendAccountId, FriendRelationshipStatus? status)
        : IFriendRelationshipReader, IUserProfileDirectory, ISharedFavoritesReader, ICatalogReferenceReader,
            IFriendDirectory, ITrackingActivityReader, IRatingActivityReader
    {
        public ProfileCard? Card { get; init; }

        public IReadOnlyList<FavoriteTitleEntry> Favorites { get; init; } = [];

        public IReadOnlyList<Guid> FriendIds { get; init; } = [];

        public Guid? ActivityCallerId { get; private set; }

        public IReadOnlyCollection<Guid> RequestedCards { get; private set; } = [];

        public GetFriendProfileUseCase ProfileUseCase() =>
            new(new TestAccountRepository(caller), this, this, this, this);

        public SocialTimeline Timeline() => new(this, this, this, this, this);

        public Task<IReadOnlyDictionary<Guid, RelationshipView>> GetWithAsync(
            Guid accountId,
            IReadOnlyCollection<Guid> otherAccountIds,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<Guid, RelationshipView>>(status is { } current
                ? new Dictionary<Guid, RelationshipView>
                {
                    [friendAccountId] = new(Guid.NewGuid(), friendAccountId, current, caller.Id,
                        FixedTimeProvider.DefaultNow, FixedTimeProvider.DefaultNow),
                }
                : new Dictionary<Guid, RelationshipView>());

        public Task<IReadOnlyList<RelationshipView>> GetFriendsPageAsync(Guid accountId, SocialCursor? cursor, int limit, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<RelationshipView>> GetRequestsPageAsync(Guid accountId, bool incoming, SocialCursor? cursor, int limit, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyDictionary<Guid, ProfileCard>> GetCardsAsync(IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken)
        {
            RequestedCards = accountIds;
            return Task.FromResult<IReadOnlyDictionary<Guid, ProfileCard>>(Card is not null && accountIds.Contains(Card.AccountId)
                ? new Dictionary<Guid, ProfileCard> { [Card.AccountId] = Card }
                : new Dictionary<Guid, ProfileCard>());
        }

        public Task<IReadOnlyList<ProfileCard>> SearchDiscoverableAsync(Guid excludedAccountId, string namePrefix, int limit, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<FavoriteTitleEntry>> GetFavoritesAsync(Guid accountId, int limit, CancellationToken cancellationToken) =>
            Task.FromResult(Favorites);

        public Task<IReadOnlyDictionary<Guid, CatalogReferenceInfo>> GetReferencesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<Guid, CatalogReferenceInfo>>(
                ids.ToDictionary(id => id, id => new CatalogReferenceInfo(id, "tmdb", "123", "movie")));

        public Task<string?> GetSeriesExternalIdAsync(Guid seriesId, CatalogProvider provider, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<int>> GetKnownSeasonNumbersAsync(string provider, string externalSeriesId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Guid>> GetAcceptedFriendIdsAsync(Guid accountId, CancellationToken cancellationToken)
        {
            ActivityCallerId = accountId;
            return Task.FromResult(FriendIds);
        }

        Task<IReadOnlyList<TrackingActivity>> ITrackingActivityReader.GetActivitiesAsync(
            IReadOnlyCollection<ActivityWindow> windows,
            TimelinePosition? before,
            int limit,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TrackingActivity>>([]);

        Task<IReadOnlyList<RatingActivity>> IRatingActivityReader.GetActivitiesAsync(
            IReadOnlyCollection<ActivityWindow> windows,
            TimelinePosition? before,
            int limit,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<RatingActivity>>([]);
    }
}
