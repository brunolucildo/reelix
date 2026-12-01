using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Reelix.Application.Authentication;
using Reelix.Application.Notifications;
using Reelix.Domain.Notifications;
using Reelix.Domain.Social;
using Reelix.Infrastructure.Persistence;
using Reelix.UnitTests.Support;

namespace Reelix.UnitTests.Moderation;

/// <summary>Reports, blocks and the owner's key against a real PostgreSQL (spec 0030, R1 to R14).</summary>
[Trait("Category", "Integration")]
public sealed class ModerationPostgresTests(PostgresAuthorizationFixture fixture)
    : IClassFixture<PostgresAuthorizationFixture>
{
    private readonly HttpClient _client = fixture.Factory.CreateClient();

    private sealed record Person(Guid Subject, Guid AccountId);

    private async Task<(HttpStatusCode Status, JsonElement Body)> CallAsync(
        Guid subject, HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", fixture.Factory.CreateToken(subject));
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await SendAsync(request);
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> AdminAsync(
        HttpMethod method, string path, object? body = null, string? key = TestHostSettings.AdminApiKey)
    {
        using var request = new HttpRequestMessage(method, path);
        if (key is not null)
        {
            request.Headers.Add("X-Admin-Key", key);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await SendAsync(request);
    }

    private async Task<(HttpStatusCode, JsonElement)> SendAsync(HttpRequestMessage request)
    {
        using var response = await _client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone());
    }

    private async Task<Person> NewPersonAsync(string name, bool isPublic = true, bool discoverable = true)
    {
        var subject = Guid.NewGuid();
        var me = await CallAsync(subject, HttpMethod.Get, "/api/v1/auth/me");
        var profile = await CallAsync(subject, HttpMethod.Put, "/api/v1/profile", new
        {
            displayName = name,
            biography = $"Bio de {name}",
            profileIsPublic = isPublic,
            favoritesArePublic = false,
            watchHistoryIsPublic = false,
            isDiscoverable = discoverable,
            ratingsSharedWithFriends = true,
        });
        Assert.Equal(HttpStatusCode.OK, profile.Status);
        return new Person(subject, me.Body.GetProperty("id").GetGuid());
    }

    private async Task BecomeFriendsAsync(Person requester, Person addressee)
    {
        var sent = await CallAsync(requester.Subject, HttpMethod.Post, "/api/v1/social/friend-requests", new { accountId = addressee.AccountId });
        Assert.Equal(HttpStatusCode.Created, sent.Status);
        var accepted = await CallAsync(addressee.Subject, HttpMethod.Put,
            $"/api/v1/social/friend-requests/{sent.Body.GetProperty("relationshipId").GetGuid()}/accept");
        Assert.Equal(HttpStatusCode.OK, accepted.Status);
    }

    private async Task<Guid> CommentAsync(Person author, Guid titleId, string content)
    {
        var created = await CallAsync(author.Subject, HttpMethod.Post, $"/api/v1/comments/movie/{titleId}", new
        {
            content,
            containsSpoiler = false,
            audience = "Public",
            requestAutomatedAnalysis = false,
        });
        Assert.Equal(HttpStatusCode.Created, created.Status);
        return created.Body.GetProperty("id").GetGuid();
    }

    private async Task<JsonElement[]> CommentsSeenByAsync(Person viewer, Guid titleId)
    {
        var list = await CallAsync(viewer.Subject, HttpMethod.Get, $"/api/v1/comments/movie/{titleId}");
        Assert.Equal(HttpStatusCode.OK, list.Status);
        return list.Body.GetProperty("items").EnumerateArray().ToArray();
    }

    [Fact]
    public async Task AReportedComment_HiddenByTheOwner_DisappearsForOthersAndStaysVisibleToItsAuthorAsBlocked()
    {
        var titleId = await fixture.CreateMovieReferenceAsync();
        var author = await NewPersonAsync("Autora");
        var reporter = await NewPersonAsync("Denunciante");
        var commentId = await CommentAsync(author, titleId, "texto ofensivo");
        Assert.Single(await CommentsSeenByAsync(reporter, titleId));

        var report = await CallAsync(reporter.Subject, HttpMethod.Post, "/api/v1/reports",
            new { targetType = "comment", targetId = commentId, reason = "harassment", details = "ofensa" });
        var again = await CallAsync(reporter.Subject, HttpMethod.Post, "/api/v1/reports",
            new { targetType = "comment", targetId = commentId, reason = "spam" });
        var reportId = report.Body.GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.Created, report.Status);
        Assert.Equal(HttpStatusCode.OK, again.Status);
        Assert.Equal(reportId, again.Body.GetProperty("id").GetGuid());
        Assert.Equal(author.AccountId, report.Body.GetProperty("ownerAccountId").GetGuid());
        Assert.Equal(author.AccountId, again.Body.GetProperty("ownerAccountId").GetGuid());
        Assert.Single(await CommentsSeenByAsync(reporter, titleId));

        await CallAsync(author.Subject, HttpMethod.Put, $"/api/v1/comments/{commentId}", new
        {
            content = "texto editado",
            containsSpoiler = false,
            audience = "Public",
            requestAutomatedAnalysis = false,
        });
        var detail = await AdminAsync(HttpMethod.Get, $"/api/v1/admin/reports/{reportId}");
        Assert.Equal(HttpStatusCode.OK, detail.Status);
        Assert.Equal("texto ofensivo", detail.Body.GetProperty("savedContent").GetString());
        Assert.Equal("texto editado", detail.Body.GetProperty("currentContent").GetString());
        Assert.Equal(reporter.AccountId, detail.Body.GetProperty("report").GetProperty("reporterAccountId").GetGuid());

        var resolved = await AdminAsync(HttpMethod.Post, $"/api/v1/admin/reports/{reportId}/resolve", new { action = "hide" });

        Assert.Equal(HttpStatusCode.OK, resolved.Status);
        Assert.Equal("resolved", resolved.Body.GetProperty("report").GetProperty("status").GetString());
        Assert.Empty(await CommentsSeenByAsync(reporter, titleId));
        var own = Assert.Single(await CommentsSeenByAsync(author, titleId));
        Assert.Equal("blocked", own.GetProperty("moderationStatus").GetString(), ignoreCase: true);
        // Nothing the author receives says who reported or that there is a report (spec 0030, R6).
        Assert.DoesNotContain("report", own.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(reporter.AccountId.ToString(), own.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Report_OfWhatTheCallerCannotSeeOrOwns_IsNotFound()
    {
        var titleId = await fixture.CreateMovieReferenceAsync();
        var author = await NewPersonAsync("Autora");
        var reporter = await NewPersonAsync("Denunciante");
        var privateProfile = await NewPersonAsync("Reservada", isPublic: false, discoverable: false);
        var commentId = await CommentAsync(author, titleId, "texto");

        var own = await CallAsync(author.Subject, HttpMethod.Post, "/api/v1/reports", new { targetType = "comment", targetId = commentId, reason = "spam" });
        var unknown = await CallAsync(reporter.Subject, HttpMethod.Post, "/api/v1/reports", new { targetType = "comment", targetId = Guid.NewGuid(), reason = "spam" });
        var hiddenProfile = await CallAsync(reporter.Subject, HttpMethod.Post, "/api/v1/reports", new { targetType = "profile", targetId = privateProfile.AccountId, reason = "spam" });
        var unknownProfile = await CallAsync(reporter.Subject, HttpMethod.Post, "/api/v1/reports", new { targetType = "profile", targetId = Guid.NewGuid(), reason = "spam" });
        var invalid = await CallAsync(reporter.Subject, HttpMethod.Post, "/api/v1/reports", new { targetType = "comment", targetId = commentId, reason = "tedio" });
        var tooLong = await CallAsync(reporter.Subject, HttpMethod.Post, "/api/v1/reports", new { targetType = "comment", targetId = commentId, reason = "spam", details = new string('a', 301) });

        Assert.Equal(HttpStatusCode.NotFound, own.Status);
        Assert.Equal(HttpStatusCode.NotFound, unknown.Status);
        Assert.Equal(HttpStatusCode.NotFound, hiddenProfile.Status);
        Assert.Equal(HttpStatusCode.NotFound, unknownProfile.Status);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.Status);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.Status);
    }

    [Fact]
    public async Task AReportedProfile_HiddenByTheOwner_ReturnsToTheNeutralDefault()
    {
        var target = await NewPersonAsync("Perfil ofensivo");
        var reporter = await NewPersonAsync("Denunciante");
        var created = await CallAsync(reporter.Subject, HttpMethod.Post, "/api/v1/reports",
            new { targetType = "profile", targetId = target.AccountId, reason = "inappropriate" });
        Assert.Equal(HttpStatusCode.Created, created.Status);
        var reportId = created.Body.GetProperty("id").GetGuid();

        var detail = await AdminAsync(HttpMethod.Get, $"/api/v1/admin/reports/{reportId}");
        Assert.Contains("Perfil ofensivo", detail.Body.GetProperty("savedContent").GetString());
        await AdminAsync(HttpMethod.Post, $"/api/v1/admin/reports/{reportId}/resolve", new { action = "hide" });

        var own = await CallAsync(target.Subject, HttpMethod.Get, "/api/v1/profile");
        Assert.Equal(JsonValueKind.Null, own.Body.GetProperty("displayName").ValueKind);
        Assert.False(own.Body.GetProperty("profileIsPublic").GetBoolean());
        Assert.False(own.Body.GetProperty("isDiscoverable").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await CallAsync(reporter.Subject, HttpMethod.Get, $"/api/v1/profile/{target.AccountId}")).Status);
    }

    [Fact]
    public async Task AReportedRating_OfAFriend_IsReportedByTheActivityIdAndHiddenFromTheFeed()
    {
        var titleId = await fixture.CreateMovieReferenceAsync();
        var author = await NewPersonAsync("Autora");
        var friend = await NewPersonAsync("Amigo");
        await BecomeFriendsAsync(author, friend);
        var rated = await CallAsync(author.Subject, HttpMethod.Put, $"/api/v1/ratings/movie/{titleId}", new { score = 1.5, audience = "Public" });
        Assert.Equal(HttpStatusCode.OK, rated.Status);
        var feed = await CallAsync(friend.Subject, HttpMethod.Get, "/api/v1/social/feed");
        var activity = feed.Body.GetProperty("items").EnumerateArray().Single(item => item.GetProperty("actorAccountId").GetGuid() == author.AccountId);
        var ratingId = activity.GetProperty("id").GetGuid();

        var report = await CallAsync(friend.Subject, HttpMethod.Post, "/api/v1/reports", new { targetType = "rating", targetId = ratingId, reason = "other" });
        var stranger = await NewPersonAsync("Desconhecido");
        var strangerReport = await CallAsync(stranger.Subject, HttpMethod.Post, "/api/v1/reports", new { targetType = "rating", targetId = ratingId, reason = "other" });
        Assert.Equal(HttpStatusCode.Created, report.Status);
        Assert.Equal(HttpStatusCode.NotFound, strangerReport.Status);

        await AdminAsync(HttpMethod.Post, $"/api/v1/admin/reports/{report.Body.GetProperty("id").GetGuid()}/resolve", new { action = "hide" });

        var after = await CallAsync(friend.Subject, HttpMethod.Get, "/api/v1/social/feed");
        Assert.DoesNotContain(after.Body.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetGuid() == ratingId);
        // The author sets it public again: the owner's hide stays.
        await CallAsync(author.Subject, HttpMethod.Put, $"/api/v1/ratings/movie/{titleId}", new { score = 2.0, audience = "Public" });
        var later = await CallAsync(friend.Subject, HttpMethod.Get, "/api/v1/social/feed");
        Assert.DoesNotContain(later.Body.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetGuid() == ratingId);
    }

    [Fact]
    public async Task Dismissing_ClosesTheReportAndLeavesTheContent()
    {
        var titleId = await fixture.CreateMovieReferenceAsync();
        var author = await NewPersonAsync("Autora");
        var reporter = await NewPersonAsync("Denunciante");
        var commentId = await CommentAsync(author, titleId, "texto");
        var report = await CallAsync(reporter.Subject, HttpMethod.Post, "/api/v1/reports", new { targetType = "comment", targetId = commentId, reason = "spoiler" });
        var reportId = report.Body.GetProperty("id").GetGuid();

        var dismissed = await AdminAsync(HttpMethod.Post, $"/api/v1/admin/reports/{reportId}/resolve", new { action = "dismiss" });
        var again = await AdminAsync(HttpMethod.Post, $"/api/v1/admin/reports/{reportId}/resolve", new { action = "hide" });

        Assert.Equal("dismissed", dismissed.Body.GetProperty("report").GetProperty("status").GetString());
        Assert.Equal("dismissed", again.Body.GetProperty("report").GetProperty("status").GetString());
        Assert.Single(await CommentsSeenByAsync(reporter, titleId));
        var open = await AdminAsync(HttpMethod.Get, "/api/v1/admin/reports?status=open");
        Assert.DoesNotContain(open.Body.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetGuid() == reportId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("chave-errada")]
    public async Task AdministrativeRoutes_WithoutTheRightKey_AnswerUnauthorizedWithoutDetails(string? key)
    {
        var response = await AdminAsync(HttpMethod.Get, "/api/v1/admin/reports", key: key);

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        // The generic 401 only: it never says whether a key is configured or how close the guess was.
        Assert.DoesNotContain("key", response.Body.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("chave", response.Body.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AdministrativeRoutes_DoNotAcceptAUserTokenInsteadOfTheKey()
    {
        var person = await NewPersonAsync("Usuária");

        var response = await CallAsync(person.Subject, HttpMethod.Get, "/api/v1/admin/reports");

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
    }

    [Fact]
    public async Task AdministrativeRoutes_DoNotReadTheKeyFromTheQueryString()
    {
        var response = await AdminAsync(HttpMethod.Get, $"/api/v1/admin/reports?key={TestHostSettings.AdminApiKey}", key: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
    }

    [Fact]
    public async Task Blocking_HidesEachSideFromTheOtherEverywhereAndEndsTheFriendship()
    {
        var titleId = await fixture.CreateMovieReferenceAsync();
        var blocker = await NewPersonAsync("Quem Bloqueia");
        var blocked = await NewPersonAsync("Bloqueada");
        await BecomeFriendsAsync(blocker, blocked);
        await CommentAsync(blocker, titleId, "do bloqueador");
        await CommentAsync(blocked, titleId, "da bloqueada");
        Assert.Equal(2, (await CommentsSeenByAsync(blocker, titleId)).Length);

        var block = await CallAsync(blocker.Subject, HttpMethod.Put, $"/api/v1/blocks/{blocked.AccountId}");
        var again = await CallAsync(blocker.Subject, HttpMethod.Put, $"/api/v1/blocks/{blocked.AccountId}");

        Assert.Equal(HttpStatusCode.NoContent, block.Status);
        Assert.Equal(HttpStatusCode.NoContent, again.Status);
        foreach (var (viewer, other, ownText) in new[] { (blocker, blocked, "do bloqueador"), (blocked, blocker, "da bloqueada") })
        {
            Assert.Equal([ownText], (await CommentsSeenByAsync(viewer, titleId)).Select(item => item.GetProperty("content").GetString()));
            Assert.Equal(HttpStatusCode.NotFound, (await CallAsync(viewer.Subject, HttpMethod.Get, $"/api/v1/profile/{other.AccountId}")).Status);
            Assert.Equal(HttpStatusCode.NotFound, (await CallAsync(viewer.Subject, HttpMethod.Get, $"/api/v1/social/friends/{other.AccountId}/profile")).Status);
            Assert.Equal(HttpStatusCode.NotFound, (await CallAsync(viewer.Subject, HttpMethod.Get, $"/api/v1/gamification/users/{other.AccountId}/badges")).Status);
            Assert.Equal(HttpStatusCode.NotFound, (await CallAsync(viewer.Subject, HttpMethod.Post, "/api/v1/social/friend-requests", new { accountId = other.AccountId })).Status);
            var friends = await CallAsync(viewer.Subject, HttpMethod.Get, "/api/v1/social/friends");
            Assert.Empty(friends.Body.GetProperty("items").EnumerateArray());
        }

        var search = await CallAsync(blocker.Subject, HttpMethod.Get, "/api/v1/social/users?query=Bloqueada");
        Assert.Empty(search.Body.EnumerateArray());
        var searchFromTheOtherSide = await CallAsync(blocked.Subject, HttpMethod.Get, "/api/v1/social/users?query=Quem");
        Assert.Empty(searchFromTheOtherSide.Body.EnumerateArray());

        var list = await CallAsync(blocker.Subject, HttpMethod.Get, "/api/v1/blocks");
        Assert.Equal(1, list.Body.GetProperty("totalCount").GetInt32());
        var person = Assert.Single(list.Body.GetProperty("items").EnumerateArray());
        Assert.Equal(blocked.AccountId, person.GetProperty("accountId").GetGuid());
        Assert.Equal("Bloqueada", person.GetProperty("displayName").GetString());
        // The blocked person has no list of who blocked them.
        Assert.Empty((await CallAsync(blocked.Subject, HttpMethod.Get, "/api/v1/blocks")).Body.GetProperty("items").EnumerateArray());

        var unblock = await CallAsync(blocker.Subject, HttpMethod.Delete, $"/api/v1/blocks/{blocked.AccountId}");
        var unblockAgain = await CallAsync(blocker.Subject, HttpMethod.Delete, $"/api/v1/blocks/{blocked.AccountId}");

        Assert.Equal(HttpStatusCode.NoContent, unblock.Status);
        Assert.Equal(HttpStatusCode.NoContent, unblockAgain.Status);
        Assert.Equal(2, (await CommentsSeenByAsync(blocker, titleId)).Length);
        Assert.Equal(HttpStatusCode.OK, (await CallAsync(blocker.Subject, HttpMethod.Get, $"/api/v1/profile/{blocked.AccountId}")).Status);
        // Unblocking does not bring the friendship back.
        Assert.Empty((await CallAsync(blocker.Subject, HttpMethod.Get, "/api/v1/social/friends")).Body.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Blocking_YourselfAnUnknownAccountOrWithoutAToken_IsRefused()
    {
        var person = await NewPersonAsync("Usuária");

        Assert.Equal(HttpStatusCode.NotFound, (await CallAsync(person.Subject, HttpMethod.Put, $"/api/v1/blocks/{person.AccountId}")).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await CallAsync(person.Subject, HttpMethod.Put, $"/api/v1/blocks/{Guid.NewGuid()}")).Status);
        using var anonymous = await _client.PutAsync($"/api/v1/blocks/{Guid.NewGuid()}", null);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task TheExportHasWhatTheAccountReportedAndBlocked_AndNeverReportsAgainstIt()
    {
        var titleId = await fixture.CreateMovieReferenceAsync();
        var author = await NewPersonAsync("Autora");
        var reporter = await NewPersonAsync("Denunciante");
        var commentId = await CommentAsync(author, titleId, "texto do autor");
        await CallAsync(reporter.Subject, HttpMethod.Post, "/api/v1/reports", new { targetType = "comment", targetId = commentId, reason = "spam", details = "meu relato" });
        await CallAsync(reporter.Subject, HttpMethod.Put, $"/api/v1/blocks/{author.AccountId}");

        var reporterExport = await CallAsync(reporter.Subject, HttpMethod.Get, "/api/v1/account/export");
        var authorExport = await CallAsync(author.Subject, HttpMethod.Get, "/api/v1/account/export");

        var moderation = reporterExport.Body.GetProperty("moderation");
        var made = Assert.Single(moderation.GetProperty("reportsMade").EnumerateArray());
        Assert.Equal("meu relato", made.GetProperty("details").GetString());
        Assert.Equal(1, moderation.GetProperty("blocksMade").GetInt32());
        Assert.DoesNotContain("texto do autor", reporterExport.Body.GetProperty("moderation").GetRawText());
        Assert.Empty(authorExport.Body.GetProperty("moderation").GetProperty("reportsMade").EnumerateArray());
        Assert.DoesNotContain("meu relato", authorExport.Body.GetRawText());
    }

    [Fact]
    public async Task ErasingAccounts_RemovesTheirBlocksUnlinksTheirReportsAndClearsTheCopyOfTheirContent()
    {
        var titleId = await fixture.CreateMovieReferenceAsync();
        var author = await NewPersonAsync("Autora");
        var reporter = await NewPersonAsync("Denunciante");
        var third = await NewPersonAsync("Terceira");
        var commentId = await CommentAsync(author, titleId, "texto do autor");
        var report = await CallAsync(reporter.Subject, HttpMethod.Post, "/api/v1/reports", new { targetType = "comment", targetId = commentId, reason = "spam" });
        var reportId = report.Body.GetProperty("id").GetGuid();
        await CallAsync(reporter.Subject, HttpMethod.Put, $"/api/v1/blocks/{third.AccountId}");
        await CallAsync(third.Subject, HttpMethod.Put, $"/api/v1/blocks/{author.AccountId}");

        await using (var scope = fixture.Factory.Services.CreateAsyncScope())
        {
            var moderation = scope.ServiceProvider.GetServices<IAccountDataContributor>().Single(item => item.Section == "moderation");
            await moderation.EraseAsync(reporter.AccountId, CancellationToken.None);
        }

        var afterReporter = await AdminAsync(HttpMethod.Get, $"/api/v1/admin/reports/{reportId}");
        Assert.Equal(JsonValueKind.Null, afterReporter.Body.GetProperty("report").GetProperty("reporterAccountId").ValueKind);
        Assert.Equal("texto do autor", afterReporter.Body.GetProperty("savedContent").GetString());
        Assert.DoesNotContain(
            (await CallAsync(third.Subject, HttpMethod.Get, "/api/v1/blocks")).Body.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("accountId").GetGuid() == reporter.AccountId);

        await using (var scope = fixture.Factory.Services.CreateAsyncScope())
        {
            var moderation = scope.ServiceProvider.GetServices<IAccountDataContributor>().Single(item => item.Section == "moderation");
            await moderation.EraseAsync(author.AccountId, CancellationToken.None);
        }

        var afterAuthor = await AdminAsync(HttpMethod.Get, $"/api/v1/admin/reports/{reportId}");
        Assert.Equal(JsonValueKind.Null, afterAuthor.Body.GetProperty("savedContent").ValueKind);
        Assert.Empty((await CallAsync(third.Subject, HttpMethod.Get, "/api/v1/blocks")).Body.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Blocking_RemovesFromTheInboxOnlyTheNotificationsCausedByTheBlockedPerson()
    {
        // Other names than the block test: the people search must not find these accounts there.
        var blocker = await NewPersonAsync("Caixa Notificada");
        var blocked = await NewPersonAsync("Causadora Zeta");
        var other = await NewPersonAsync("Outra Pessoa");
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ReelixDbContext>();
        var now = DateTimeOffset.UtcNow;
        async Task<Guid> NotifyAsync(Person actor)
        {
            var socialEvent = SocialEvent.Create(SocialEventType.FriendRequested, actor.AccountId, blocker.AccountId, now);
            dbContext.SocialEvents.Add(socialEvent);
            var notification = UserNotification.Create(
                blocker.AccountId, NotificationCategory.Social, "social:" + socialEvent.Id, "Solicitação", "Uma solicitação foi recebida.", "/social", now);
            dbContext.UserNotifications.Add(notification);
            await dbContext.SaveChangesAsync();
            return notification.Id;
        }

        var fromBlocked = await NotifyAsync(blocked);
        var fromOther = await NotifyAsync(other);

        await scope.ServiceProvider.GetRequiredService<INotificationsAboutAccount>()
            .RemoveAsync(blocker.AccountId, blocked.AccountId, CancellationToken.None);

        var left = await dbContext.UserNotifications.AsNoTracking()
            .Where(item => item.AccountId == blocker.AccountId).Select(item => item.Id).ToArrayAsync();
        Assert.DoesNotContain(fromBlocked, left);
        Assert.Contains(fromOther, left);
    }

    [Fact]
    public async Task ReportsAreLimitedToTenPerHourPerAccount()
    {
        var titleId = await fixture.CreateMovieReferenceAsync();
        var authors = new[] { await NewPersonAsync("Autora A"), await NewPersonAsync("Autora B") };
        var reporter = await NewPersonAsync("Denunciante");
        var statuses = new List<HttpStatusCode>();
        for (var attempt = 0; attempt < 11; attempt++)
        {
            // Two authors, because writing comments has its own limit of ten a minute per person.
            var commentId = await CommentAsync(authors[attempt % 2], titleId, $"texto {attempt}");
            statuses.Add((await CallAsync(reporter.Subject, HttpMethod.Post, "/api/v1/reports", new { targetType = "comment", targetId = commentId, reason = "spam" })).Status);
        }

        Assert.Equal(10, statuses.Count(status => status == HttpStatusCode.Created));
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[^1]);
    }
}
