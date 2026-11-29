using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Reelix.Domain.Ratings;
using Reelix.Domain.Social;
using Reelix.Domain.Tracking;

namespace Reelix.UnitTests.Characterization;

/// <summary>
/// Batch 0 of spec 0016 for the eleven Social routes: search and discoverability, the friend
/// request life cycle with its 400/404/409 problems, friend profile fields by consent, the feed
/// consent windows, cursors and tie-breaks, a concurrent duplicate request and the
/// <c>social-search</c>/<c>social-write</c> rate limits. Recorded on the code before the refactoring.
/// </summary>
[Trait("Category", "Integration")]
[Collection(PostgresCharacterizationCollection.Name)]
public sealed class SocialHttpCharacterizationTests(PostgresCharacterizationFixture fixture)
    : Spec0016CharacterizationBase(fixture)
{
    private static object Profile(
        string name,
        bool isPublic = false,
        bool discoverable = false,
        bool shareHistory = false,
        bool shareFavorites = false,
        bool shareRatings = false,
        string? avatar = null) =>
        new
        {
            displayName = name,
            biography = $"Bio de {name}.",
            profileIsPublic = isPublic,
            favoritesArePublic = false,
            watchHistoryIsPublic = false,
            isDiscoverable = discoverable,
            watchHistorySharedWithFriends = shareHistory,
            favoritesSharedWithFriends = shareFavorites,
            ratingsSharedWithFriends = shareRatings,
            avatarKey = avatar,
        };

    [Fact]
    public async Task FriendRequests_KeepTheirContract()
    {
        var ana = await AccountAsync("ana", Profile("Zana", isPublic: true));
        var bruno = await AccountAsync("bruno", Profile("Zbruno", discoverable: true));
        var carla = await AccountAsync("carla", Profile("Zcarla"));
        var dani = await AccountAsync("dani");
        var eva = await AccountAsync("eva", Profile("Zeva", discoverable: true));
        var fabio = await AccountAsync("fabio", Profile("Zfabio", discoverable: true));
        var gil = await AccountAsync("gil", Profile("Zgil", discoverable: true));
        var stranger = Name(Guid.NewGuid(), "stranger-subject");

        Golden("social-search-too-short", await GetAsync(ana.Subject, "/api/v1/social/users?query=Z"));
        Golden("social-search-too-long", await GetAsync(ana.Subject, $"/api/v1/social/users?query={new string('z', 51)}"));
        Golden("social-search-prefix", await GetAsync(ana.Subject, "/api/v1/social/users?query=Zb"));
        Golden("social-search-many", await GetAsync(ana.Subject, "/api/v1/social/users?query=%20zA%20&limit=0"));
        Golden("social-search-hidden", await GetAsync(ana.Subject, "/api/v1/social/users?query=Zca"));
        Golden("social-search-wildcard-escaped", await GetAsync(ana.Subject, "/api/v1/social/users?query=Z%25"));
        Golden("social-search-without-account", await GetAsync(stranger, "/api/v1/social/users?query=Za&limit=1"));

        var request = await PostAsync(ana.Subject, "/api/v1/social/friend-requests", new { accountId = bruno.AccountId });
        NameFrom(request, "relationshipId", "ana-bruno");
        Golden("social-request-created", request);
        Golden("social-request-hidden-profile", await PostAsync(ana.Subject, "/api/v1/social/friend-requests", new { accountId = carla.AccountId }));
        Golden("social-request-self", await PostAsync(ana.Subject, "/api/v1/social/friend-requests", new { accountId = ana.AccountId }));
        Golden("social-request-without-profile", await PostAsync(ana.Subject, "/api/v1/social/friend-requests", new { accountId = dani.AccountId }));
        Golden("social-request-duplicate", await PostAsync(ana.Subject, "/api/v1/social/friend-requests", new { accountId = bruno.AccountId }));
        Golden("social-search-after-request", await GetAsync(ana.Subject, "/api/v1/social/users?query=Zb"));
        Golden("social-search-as-addressee", await GetAsync(bruno.Subject, "/api/v1/social/users?query=Zan"));

        Golden("social-requests-incoming", await GetAsync(bruno.Subject, "/api/v1/social/friend-requests"));
        Golden("social-requests-outgoing", await GetAsync(ana.Subject, "/api/v1/social/friend-requests?direction=outgoing"));
        Golden("social-requests-explicit-incoming", await GetAsync(ana.Subject, "/api/v1/social/friend-requests?direction=incoming"));
        Golden("social-requests-invalid-direction", await GetAsync(ana.Subject, "/api/v1/social/friend-requests?direction=Outgoing"));
        Golden("social-requests-invalid-cursor", await GetAsync(ana.Subject, "/api/v1/social/friend-requests?cursor=nao-e-cursor"));
        Golden("social-requests-without-account", await GetAsync(stranger, "/api/v1/social/friend-requests"));

        var anaBruno = Names.First(item => item.Value == "ana-bruno").Key;
        Golden("social-accept-by-requester", await PutAsync(ana.Subject, $"/api/v1/social/friend-requests/{anaBruno}/accept", new { }));
        Golden("social-accept-by-outsider", await PutAsync(dani.Subject, $"/api/v1/social/friend-requests/{anaBruno}/accept", new { }));
        Golden("social-accept-unknown", await PutAsync(dani.Subject, $"/api/v1/social/friend-requests/{Guid.NewGuid()}/accept", new { }));
        Clock.Advance(TimeSpan.FromMinutes(1));
        Golden("social-accept", await PutAsync(bruno.Subject, $"/api/v1/social/friend-requests/{anaBruno}/accept", new { }));
        Golden("social-accept-again", await PutAsync(bruno.Subject, $"/api/v1/social/friend-requests/{anaBruno}/accept", new { }));
        Golden("social-request-while-friends", await PostAsync(bruno.Subject, "/api/v1/social/friend-requests", new { accountId = ana.AccountId }));

        var evaBruno = await PostAsync(eva.Subject, "/api/v1/social/friend-requests", new { accountId = bruno.AccountId });
        NameFrom(evaBruno, "relationshipId", "eva-bruno");
        Golden("social-decline", await PutAsync(bruno.Subject, $"/api/v1/social/friend-requests/{Names.First(item => item.Value == "eva-bruno").Key}/decline", new { }));
        Golden("social-decline-again", await PutAsync(bruno.Subject, $"/api/v1/social/friend-requests/{Names.First(item => item.Value == "eva-bruno").Key}/decline", new { }));
        Clock.Advance(TimeSpan.FromMinutes(1));
        Golden("social-request-after-decline", await PostAsync(eva.Subject, "/api/v1/social/friend-requests", new { accountId = bruno.AccountId }));

        var fabioBruno = await PostAsync(fabio.Subject, "/api/v1/social/friend-requests", new { accountId = bruno.AccountId });
        NameFrom(fabioBruno, "relationshipId", "fabio-bruno");
        var fabioBrunoId = Names.First(item => item.Value == "fabio-bruno").Key;
        Golden("social-cancel-by-addressee", await DeleteAsync(bruno.Subject, $"/api/v1/social/friend-requests/{fabioBrunoId}"));
        Golden("social-cancel", await DeleteAsync(fabio.Subject, $"/api/v1/social/friend-requests/{fabioBrunoId}"));
        Golden("social-cancel-again", await DeleteAsync(fabio.Subject, $"/api/v1/social/friend-requests/{fabioBrunoId}"));
        Golden("social-cancel-unknown", await DeleteAsync(fabio.Subject, $"/api/v1/social/friend-requests/{Guid.NewGuid()}"));

        Clock.Advance(TimeSpan.FromMinutes(1));
        var gilBruno = await PostAsync(gil.Subject, "/api/v1/social/friend-requests", new { accountId = bruno.AccountId });
        NameFrom(gilBruno, "relationshipId", "gil-bruno");

        Golden("social-friends-ana", await GetAsync(ana.Subject, "/api/v1/social/friends"));
        Golden("social-friends-bruno", await GetAsync(bruno.Subject, "/api/v1/social/friends"));
        Golden("social-friends-invalid-cursor", await GetAsync(bruno.Subject, "/api/v1/social/friends?cursor=%%%"));
        Golden("social-friends-without-account", await GetAsync(stranger, "/api/v1/social/friends"));
        Golden("social-requests-bruno-after", await GetAsync(bruno.Subject, "/api/v1/social/friend-requests"));

        Golden("social-remove-by-outsider", await DeleteAsync(dani.Subject, $"/api/v1/social/friends/{anaBruno}"));
        Golden("social-remove-pending", await DeleteAsync(gil.Subject, $"/api/v1/social/friends/{Names.First(item => item.Value == "gil-bruno").Key}"));
        Clock.Advance(TimeSpan.FromMinutes(1));
        Golden("social-remove", await DeleteAsync(ana.Subject, $"/api/v1/social/friends/{anaBruno}"));
        Golden("social-remove-again", await DeleteAsync(bruno.Subject, $"/api/v1/social/friends/{anaBruno}"));
        Golden("social-friends-after-remove", await GetAsync(ana.Subject, "/api/v1/social/friends"));
        Golden("social-request-after-remove", await PostAsync(bruno.Subject, "/api/v1/social/friend-requests", new { accountId = ana.AccountId }));
    }

    [Fact]
    public async Task FriendProfiles_ExposeOnlyWhatConsentAllows()
    {
        var movie = await SeedTitleAsync("962001", "movie", "movie");
        var series = await SeedTitleAsync("962002", "series", "series");
        var ana = await AccountAsync("ana", Profile("Ana", isPublic: true, shareFavorites: true, shareHistory: true, avatar: "noir"));
        var bruno = await AccountAsync("bruno", Profile("Bruno", discoverable: true));
        var carla = await AccountAsync("carla", Profile("Carla"));
        var dani = await AccountAsync("dani");
        var eva = await AccountAsync("eva", Profile("Eva", discoverable: true, shareFavorites: true, shareRatings: true));
        var stranger = Name(Guid.NewGuid(), "stranger-subject");
        Assert.Equal(HttpStatusCode.OK, (await PutAsync(ana.Subject, $"/api/v1/favorites/{movie}", new { contentType = "movie" })).Status);
        Assert.Equal(HttpStatusCode.OK, (await PutAsync(ana.Subject, $"/api/v1/favorites/{series}", new { contentType = "series" })).Status);
        Assert.Equal(HttpStatusCode.OK, (await PutAsync(eva.Subject, $"/api/v1/favorites/{movie}", new { contentType = "movie" })).Status);
        await Fixture.MakeFriendsAsync(ana.AccountId, bruno.AccountId);
        var pending = await PostAsync(eva.Subject, "/api/v1/social/friend-requests", new { accountId = bruno.AccountId });
        NameFrom(pending, "relationshipId", "eva-bruno");
        await NameRelationshipsAsync(ana.AccountId, "ana");

        Golden("social-profile-friend-sharing", await GetAsync(bruno.Subject, $"/api/v1/social/friends/{ana.AccountId}/profile"));
        Golden("social-profile-friend-not-sharing", await GetAsync(ana.Subject, $"/api/v1/social/friends/{bruno.AccountId}/profile"));
        Golden("social-profile-pending-sharing", await GetAsync(bruno.Subject, $"/api/v1/social/friends/{eva.AccountId}/profile"));
        Golden("social-profile-pending-as-requester", await GetAsync(eva.Subject, $"/api/v1/social/friends/{bruno.AccountId}/profile"));
        Golden("social-profile-public-stranger", await GetAsync(dani.Subject, $"/api/v1/social/friends/{ana.AccountId}/profile"));
        Golden("social-profile-discoverable-stranger", await GetAsync(dani.Subject, $"/api/v1/social/friends/{eva.AccountId}/profile"));
        Golden("social-profile-hidden", await GetAsync(dani.Subject, $"/api/v1/social/friends/{carla.AccountId}/profile"));
        Golden("social-profile-hidden-self", await GetAsync(carla.Subject, $"/api/v1/social/friends/{carla.AccountId}/profile"));
        Golden("social-profile-without-profile", await GetAsync(ana.Subject, $"/api/v1/social/friends/{dani.AccountId}/profile"));
        Golden("social-profile-unknown", await GetAsync(ana.Subject, $"/api/v1/social/friends/{Guid.NewGuid()}/profile"));
        Golden("social-profile-without-account", await GetAsync(stranger, $"/api/v1/social/friends/{ana.AccountId}/profile"));
    }

    [Fact]
    public async Task Feed_FollowsTheConsentWindowsAndPagesByCursor()
    {
        var titles = new List<Guid>();
        for (var index = 0; index < 24; index++)
        {
            titles.Add(await SeedTitleAsync($"9630{index:00}", "movie", $"movie-{index:00}"));
        }

        var series = await SeedTitleAsync("963100", "series", "series");
        var episode = await SeedEpisodeAsync("963101", series, "episode");
        var ana = await AccountAsync("ana", Profile("Ana", isPublic: true, avatar: "comedy"));
        var bruno = await AccountAsync("bruno", Profile("Bruno", discoverable: true));
        var carla = await AccountAsync("carla");
        var dani = await AccountAsync("dani", Profile("Dani", discoverable: true, shareHistory: true, shareRatings: true));
        var stranger = Name(Guid.NewGuid(), "stranger-subject");
        await Fixture.MakeFriendsAsync(ana.AccountId, bruno.AccountId);
        await Fixture.MakeFriendsAsync(dani.AccountId, bruno.AccountId);

        Clock.Advance(TimeSpan.FromMinutes(1));
        await WatchAsync(ana.Subject, titles[0]);
        await RateAsync(ana.Subject, titles[0], "public");
        Clock.Advance(TimeSpan.FromMinutes(1));
        await PutAsync(ana.Subject, "/api/v1/profile", Profile("Ana", isPublic: true, shareHistory: true, shareRatings: true, avatar: "comedy"));
        Clock.Advance(TimeSpan.FromMinutes(1));
        await WatchAsync(ana.Subject, titles[1]);
        Clock.Advance(TimeSpan.FromMinutes(1));
        await RateAsync(ana.Subject, titles[1], "public");
        Clock.Advance(TimeSpan.FromMinutes(1));
        await RateAsync(ana.Subject, titles[2], "private");
        Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(HttpStatusCode.OK, (await PutAsync(ana.Subject, $"/api/v1/tracking/series/{series}/episodes/{episode}", new { watchedAt = (DateTimeOffset?)null })).Status);
        Clock.Advance(TimeSpan.FromMinutes(1));
        await RateAsync(dani.Subject, titles[3], "public");
        await NameActivitiesAsync();

        Golden("social-feed-bruno", await GetAsync(bruno.Subject, "/api/v1/social/feed"));
        Golden("social-feed-ana", await GetAsync(ana.Subject, "/api/v1/social/feed"));
        Golden("social-feed-not-friend", await GetAsync(carla.Subject, "/api/v1/social/feed"));
        Golden("social-feed-without-account", await GetAsync(stranger, "/api/v1/social/feed"));
        Golden("social-feed-invalid-cursor", await GetAsync(bruno.Subject, "/api/v1/social/feed?cursor=abc"));
        Golden("social-activities-of-ana", await GetAsync(bruno.Subject, $"/api/v1/social/friends/{ana.AccountId}/activities"));
        Golden("social-activities-not-friend", await GetAsync(carla.Subject, $"/api/v1/social/friends/{ana.AccountId}/activities"));
        Golden("social-activities-invalid-cursor", await GetAsync(bruno.Subject, $"/api/v1/social/friends/{ana.AccountId}/activities?cursor=abc"));

        Clock.Advance(TimeSpan.FromMinutes(1));
        await PutAsync(ana.Subject, "/api/v1/profile", Profile("Ana", isPublic: true, shareHistory: false, shareRatings: true, avatar: "comedy"));
        Golden("social-feed-history-consent-off", await GetAsync(bruno.Subject, "/api/v1/social/feed"));
        Clock.Advance(TimeSpan.FromMinutes(1));
        await PutAsync(ana.Subject, "/api/v1/profile", Profile("Ana", isPublic: true, shareHistory: true, shareRatings: true, avatar: "comedy"));
        Golden("social-feed-history-consent-renewed", await GetAsync(bruno.Subject, "/api/v1/social/feed"));

        for (var index = 4; index < 24; index++)
        {
            Clock.Advance(TimeSpan.FromSeconds(10));
            await WatchAsync(ana.Subject, titles[index]);
        }

        await NameActivitiesAsync();
        var first = await GetAsync(bruno.Subject, "/api/v1/social/feed");
        Golden("social-feed-page-1", first);
        var cursor = first.Json().GetProperty("nextCursor").GetString();
        Golden("social-feed-page-2", await GetAsync(bruno.Subject, $"/api/v1/social/feed?cursor={cursor}"));
        var friendFirst = await GetAsync(bruno.Subject, $"/api/v1/social/friends/{ana.AccountId}/activities");
        Golden("social-activities-page-1", friendFirst);
        var friendCursor = friendFirst.Json().GetProperty("nextCursor").GetString();
        Golden("social-activities-page-2", await GetAsync(bruno.Subject, $"/api/v1/social/friends/{ana.AccountId}/activities?cursor={friendCursor}"));
    }

    [Fact]
    public async Task Feed_BreaksTiesByIdInDatabaseOrderAcrossSources()
    {
        var ana = await AccountAsync("ana", Profile("Ana", shareHistory: true, shareRatings: true));
        var bruno = await AccountAsync("bruno");
        await Fixture.MakeFriendsAsync(ana.AccountId, bruno.AccountId);
        Clock.Advance(TimeSpan.FromMinutes(1));
        var at = Clock.GetUtcNow();
        var expected = new List<(DateTimeOffset At, Guid Id)>();
        await using (var dbContext = Fixture.CreateDbContext())
        {
            for (var index = 0; index < 13; index++)
            {
                var occurredAt = at.AddSeconds(index % 3);
                var movie = Reelix.Domain.Catalog.ExternalCatalogReference.Create("tmdb", Guid.NewGuid().ToString("N"), "movie", at);
                dbContext.ExternalCatalogReferences.Add(movie);
                await dbContext.SaveChangesAsync();
                if (index % 2 == 0)
                {
                    var record = TrackingRecord.CreateMovie(ana.AccountId, movie.Id, occurredAt, occurredAt);
                    dbContext.TrackingRecords.Add(record);
                    expected.Add((occurredAt, record.Id));
                }
                else
                {
                    var rating = UserRating.Create(ana.AccountId, movie.Id, ReviewTargetType.Movie, null, 4, ReviewAudience.Public, occurredAt);
                    dbContext.UserRatings.Add(rating);
                    expected.Add((occurredAt, rating.Id));
                }
            }

            await dbContext.SaveChangesAsync();
        }

        var ordered = expected
            .OrderByDescending(item => item.At)
            .ThenByDescending(item => item.Id.ToString(), StringComparer.Ordinal)
            .Select(item => item.Id)
            .ToArray();
        var feed = await GetAsync(bruno.Subject, "/api/v1/social/feed");
        var ids = feed.Json().GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToArray();

        Assert.Equal(ordered, ids);
    }

    [Fact]
    public async Task FriendsAndRequests_PageByCursor()
    {
        var hub = await AccountAsync("hub", Profile("Hub", discoverable: true));
        await using (var dbContext = Fixture.CreateDbContext())
        {
            for (var index = 0; index < 21; index++)
            {
                Clock.Advance(TimeSpan.FromSeconds(1));
                var friend = await Fixture.CreateAccountAsync();
                Name(friend.AccountId, $"friend-{index:00}");
                var relationship = FriendRelationship.Create(friend.AccountId, hub.AccountId, Clock.GetUtcNow());
                relationship.Accept(hub.AccountId, Clock.GetUtcNow());
                dbContext.FriendRelationships.Add(relationship);
                Name(relationship.Id, $"friendship-{index:00}");
                var requester = await Fixture.CreateAccountAsync();
                Name(requester.AccountId, $"requester-{index:00}");
                var request = FriendRelationship.Create(requester.AccountId, hub.AccountId, Clock.GetUtcNow());
                dbContext.FriendRelationships.Add(request);
                Name(request.Id, $"request-{index:00}");
            }

            await dbContext.SaveChangesAsync();
        }

        var friends = await GetAsync(hub.Subject, "/api/v1/social/friends");
        Golden("social-friends-page-1", friends);
        Golden("social-friends-page-2", await GetAsync(hub.Subject, $"/api/v1/social/friends?cursor={friends.Json().GetProperty("nextCursor").GetString()}"));
        var requests = await GetAsync(hub.Subject, "/api/v1/social/friend-requests");
        Golden("social-requests-page-1", requests);
        Golden("social-requests-page-2", await GetAsync(hub.Subject, $"/api/v1/social/friend-requests?cursor={requests.Json().GetProperty("nextCursor").GetString()}"));
    }

    [Fact]
    public async Task ConcurrentDuplicateRequests_CreateOneRelationshipAndOneEvent()
    {
        var ana = await AccountAsync("ana", Profile("Ana"));
        var bruno = await AccountAsync("bruno", Profile("Bruno", discoverable: true));

        var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ =>
            PostAsync(ana.Subject, "/api/v1/social/friend-requests", new { accountId = bruno.AccountId })));

        Assert.Single(results, result => result.Status == HttpStatusCode.Created);
        var conflict = Assert.Single(results, result => result.Status == HttpStatusCode.Conflict);
        Assert.Equal("A solicitação não pode ser enviada.", conflict.Json().GetProperty("title").GetString());
        await using var dbContext = Fixture.CreateDbContext();
        Assert.Equal(1, await dbContext.FriendRelationships.CountAsync(item =>
            item.RequesterAccountId == ana.AccountId && item.AddresseeAccountId == bruno.AccountId));
        Assert.Equal(1, await dbContext.SocialEvents.CountAsync(item =>
            item.ActorAccountId == ana.AccountId && item.RecipientAccountId == bruno.AccountId && item.EventType == "friend.requested"));
    }

    [Fact]
    public async Task AcceptingWritesTheAcceptedEventAndDecliningWritesNone()
    {
        var ana = await AccountAsync("ana", Profile("Ana"));
        var bruno = await AccountAsync("bruno", Profile("Bruno", discoverable: true));
        var carla = await AccountAsync("carla", Profile("Carla", discoverable: true));
        var accepted = (await PostAsync(ana.Subject, "/api/v1/social/friend-requests", new { accountId = bruno.AccountId })).Json().GetProperty("relationshipId").GetGuid();
        var declined = (await PostAsync(ana.Subject, "/api/v1/social/friend-requests", new { accountId = carla.AccountId })).Json().GetProperty("relationshipId").GetGuid();

        await PutAsync(bruno.Subject, $"/api/v1/social/friend-requests/{accepted}/accept", new { });
        await PutAsync(carla.Subject, $"/api/v1/social/friend-requests/{declined}/decline", new { });

        await using var dbContext = Fixture.CreateDbContext();
        var events = await dbContext.SocialEvents
            .Where(item => item.ActorAccountId == ana.AccountId || item.RecipientAccountId == ana.AccountId)
            .OrderBy(item => item.EventType)
            .ThenBy(item => item.RecipientAccountId == bruno.AccountId ? 0 : 1)
            .Select(item => new { item.EventType, item.ActorAccountId, item.RecipientAccountId })
            .ToArrayAsync();
        Assert.Equal(
            [
                new { EventType = "friend.accepted", ActorAccountId = bruno.AccountId, RecipientAccountId = ana.AccountId },
                new { EventType = "friend.requested", ActorAccountId = ana.AccountId, RecipientAccountId = bruno.AccountId },
                new { EventType = "friend.requested", ActorAccountId = ana.AccountId, RecipientAccountId = carla.AccountId },
            ],
            events);
    }

    [Theory]
    [InlineData("POST", "/api/v1/social/friend-requests")]
    [InlineData("PUT", "/api/v1/social/friend-requests/{0}/accept")]
    [InlineData("PUT", "/api/v1/social/friend-requests/{0}/decline")]
    [InlineData("DELETE", "/api/v1/social/friend-requests/{0}")]
    [InlineData("DELETE", "/api/v1/social/friends/{0}")]
    public async Task WriteRoutes_ShareTheSocialWriteLimit(string method, string template)
    {
        var subject = Guid.NewGuid();
        var path = string.Format(template, Guid.NewGuid());

        var accepted = await CountUntilRejectedAsync(() => SendAsync(
            new HttpMethod(method),
            subject,
            path,
            method == "DELETE" ? null : new { accountId = Guid.NewGuid() }));

        Assert.Equal(8, accepted);
    }

    [Fact]
    public async Task Search_HasItsOwnLimit()
    {
        var subject = Guid.NewGuid();

        Assert.Equal(20, await CountUntilRejectedAsync(() => GetAsync(subject, "/api/v1/social/users?query=zz")));
    }

    [Theory]
    [InlineData("/api/v1/social/friend-requests")]
    [InlineData("/api/v1/social/friends")]
    [InlineData("/api/v1/social/feed")]
    [InlineData("/api/v1/social/friends/{0}/profile")]
    [InlineData("/api/v1/social/friends/{0}/activities")]
    public async Task ReadRoutes_AreNotRateLimited(string template)
    {
        var subject = Guid.NewGuid();
        var path = string.Format(template, Guid.NewGuid());

        Assert.Equal(30, await CountUntilRejectedAsync(() => GetAsync(subject, path)));
    }

    private async Task WatchAsync(Guid subject, Guid movie) =>
        Assert.Equal(HttpStatusCode.OK, (await PutAsync(subject, $"/api/v1/tracking/movies/{movie}", new { watchedAt = (DateTimeOffset?)null })).Status);

    private async Task RateAsync(Guid subject, Guid movie, string audience) =>
        Assert.Equal(HttpStatusCode.OK, (await PutAsync(subject, $"/api/v1/ratings/movie/{movie}", new { score = 4, audience })).Status);

    private async Task NameActivitiesAsync()
    {
        await using var dbContext = Fixture.CreateDbContext();
        foreach (var record in await dbContext.TrackingRecords.AsNoTracking().ToArrayAsync())
        {
            if (Names.TryGetValue(record.TargetId, out var target))
            {
                Name(record.Id, $"watched-{target}");
            }
        }

        foreach (var rating in await dbContext.UserRatings.AsNoTracking().ToArrayAsync())
        {
            if (Names.TryGetValue(rating.TargetId, out var target) && Names.TryGetValue(rating.AccountId, out var owner))
            {
                Name(rating.Id, $"rating-{owner}-{target}");
            }
        }
    }

    private async Task NameRelationshipsAsync(Guid accountId, string owner)
    {
        await using var dbContext = Fixture.CreateDbContext();
        foreach (var relationship in await dbContext.FriendRelationships.AsNoTracking()
                     .Where(item => item.FirstAccountId == accountId || item.SecondAccountId == accountId)
                     .ToArrayAsync())
        {
            var other = relationship.OtherAccount(accountId);
            Name(relationship.Id, $"{owner}-{(Names.TryGetValue(other, out var name) ? name : "other")}");
        }
    }
}
