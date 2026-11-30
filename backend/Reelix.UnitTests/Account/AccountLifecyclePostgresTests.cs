using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Reelix.Application.Authentication;
using Reelix.Domain.Notifications;
using Reelix.Domain.Ratings;
using Reelix.Domain.Social;
using Reelix.Domain.Tracking;
using Reelix.Domain.Users;
using Reelix.Infrastructure.Persistence;
using Reelix.UnitTests.Common;
using Reelix.UnitTests.Support;

namespace Reelix.UnitTests.Account;

/// <summary>
/// The account lifecycle of spec 0027 against a real PostgreSQL through the whole host (needs Docker):
/// export, scheduling with a recent sign-in, deactivation (blocked for the owner, invisible to the
/// others), cancelling, and the definitive deletion with the anonymization of public content.
/// </summary>
[Trait("Category", "Integration")]
public sealed class AccountLifecyclePostgresTests(PostgresAuthorizationFixture fixture)
    : IClassFixture<PostgresAuthorizationFixture>
{
    private static readonly DateTimeOffset Moment = new(2030, 6, 15, 10, 0, 0, TimeSpan.Zero);

    private sealed record Person(Guid Subject, Guid AccountId, string Name);

    private async Task<Person> NewPersonAsync(string name)
    {
        var subject = Guid.NewGuid();
        using var client = fixture.Factory.CreateClient();
        using var response = await Send(client, HttpMethod.Get, "/api/v1/auth/me", subject);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Json(response);
        var accountId = body.GetProperty("id").GetGuid();
        await using var scope = Scope(out var context);
        var profile = UserProfile.Create(accountId);
        profile.Update(
            name,
            "Gosto de ficção científica.",
            profileIsPublic: true,
            favoritesArePublic: true,
            watchHistoryIsPublic: true,
            Moment,
            isDiscoverable: true,
            watchHistorySharedWithFriends: true,
            favoritesSharedWithFriends: true,
            ratingsSharedWithFriends: true);
        context.UserProfiles.Add(profile);
        await context.SaveChangesAsync();
        return new Person(subject, accountId, name);
    }

    private AsyncServiceScope Scope(out ReelixDbContext context)
    {
        var scope = fixture.Factory.Services.CreateAsyncScope();
        context = scope.ServiceProvider.GetRequiredService<ReelixDbContext>();
        return scope;
    }

    private Task<HttpResponseMessage> Send(
        HttpClient client,
        HttpMethod method,
        string path,
        Guid subject,
        DateTimeOffset? issuedAt = null)
    {
        var request = new HttpRequestMessage(method, path);
        var token = issuedAt is { } instant
            ? fixture.Factory.CreateToken(subject, instant)
            : fixture.Factory.CreateToken(subject);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client.SendAsync(request);
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();

    private async Task<(Guid Public, Guid Private)> SeedRichAccountAsync(Person ana, Person bia)
    {
        var publicMovie = await fixture.CreateMovieReferenceAsync();
        var privateMovie = await fixture.CreateMovieReferenceAsync();
        await using var scope = Scope(out var context);
        context.TrackingRecords.Add(TrackingRecord.CreateMovie(ana.AccountId, publicMovie, Moment));
        context.UserWatchlistTitles.Add(UserWatchlistTitle.Create(ana.AccountId, privateMovie, "movie", Moment));
        var list = UserCustomList.Create(ana.AccountId, "Ficção para domingo", null, Moment);
        context.UserCustomLists.Add(list);
        context.UserCustomListTitles.Add(UserCustomListTitle.Create(list.Id, publicMovie, "movie", 0, Moment));
        context.UserRatings.Add(UserRating.Create(ana.AccountId, publicMovie, ReviewTargetType.Movie, null, 4.5m, ReviewAudience.Public, Moment));
        context.UserRatings.Add(UserRating.Create(ana.AccountId, privateMovie, ReviewTargetType.Movie, null, 2m, ReviewAudience.Private, Moment));
        context.UserComments.Add(UserComment.Create(ana.AccountId, publicMovie, ReviewTargetType.Movie, null, "Final memorável.", false, ReviewAudience.Public, false, false, Moment));
        context.UserComments.Add(UserComment.Create(ana.AccountId, privateMovie, ReviewTargetType.Movie, null, "Anotação só minha.", false, ReviewAudience.Private, false, false, Moment));
        var friendship = FriendRelationship.Create(ana.AccountId, bia.AccountId, Moment);
        friendship.Accept(bia.AccountId, Moment);
        context.FriendRelationships.Add(friendship);
        var socialEvent = SocialEvent.Create(SocialEventType.FriendRequested, ana.AccountId, bia.AccountId, Moment);
        context.SocialEvents.Add(socialEvent);
        context.UserNotifications.Add(UserNotification.Create(
            bia.AccountId, NotificationCategory.Social, $"social:{socialEvent.Id}",
            "Ana quer ser sua amiga", "Responda em Amigos.", "/social", Moment));
        context.UserNotifications.Add(UserNotification.Create(
            ana.AccountId, NotificationCategory.Social, Guid.NewGuid().ToString("N"),
            "Bia aceitou seu pedido", "Agora vocês são amigos.", "/social", Moment));
        context.UserNotifications.Add(UserNotification.Create(
            bia.AccountId, NotificationCategory.Premiere, Guid.NewGuid().ToString("N"),
            "Estreia de hoje", "Uma estreia da semana.", "/notifications", Moment));
        context.GamificationPreferences.Add(Reelix.Domain.Gamification.GamificationPreferences.Create(ana.AccountId, Moment));
        await context.SaveChangesAsync();
        return (publicMovie, privateMovie);
    }

    [Fact]
    public async Task Export_HoldsTheCallersDataOfEveryModuleAndNothingOfAnotherAccount()
    {
        var ana = await NewPersonAsync("Ana Ponta");
        var bia = await NewPersonAsync("Bia Cena");
        await SeedRichAccountAsync(ana, bia);
        using var client = fixture.Factory.CreateClient();

        using var response = await Send(client, HttpMethod.Get, "/api/v1/account/export", ana.Subject);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.StartsWith("attachment; filename=\"reelix-meus-dados-", response.Content.Headers.ContentDisposition?.ToString());
        var export = await Json(response);
        Assert.Equal(ana.AccountId, export.GetProperty("account").GetProperty("id").GetGuid());
        Assert.Equal("Ana Ponta", export.GetProperty("users").GetProperty("profile").GetProperty("displayName").GetString());
        Assert.Equal(1, export.GetProperty("tracking").GetProperty("history").GetArrayLength());
        Assert.Equal(1, export.GetProperty("lists").GetProperty("watchlist").GetArrayLength());
        Assert.Equal(1, export.GetProperty("lists").GetProperty("lists").GetArrayLength());
        Assert.Equal(2, export.GetProperty("ratings").GetProperty("ratings").GetArrayLength());
        Assert.Equal(2, export.GetProperty("ratings").GetProperty("comments").GetArrayLength());
        Assert.Equal(1, export.GetProperty("notifications").GetProperty("inbox").GetArrayLength());
        Assert.Equal("Bia Cena", export.GetProperty("social").GetProperty("friendships")[0].GetProperty("displayName").GetString());
        Assert.True(export.TryGetProperty("gamification", out _));
        var text = export.GetRawText();
        Assert.DoesNotContain("Estreia de hoje", text);
        Assert.DoesNotContain(bia.AccountId.ToString(), text);
    }

    [Fact]
    public async Task Export_OfAFreshAccount_HasEmptySectionsInsteadOfAnError()
    {
        var person = await NewPersonAsync("Recém Chegada");
        using var client = fixture.Factory.CreateClient();

        using var response = await Send(client, HttpMethod.Get, "/api/v1/account/export", person.Subject);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var export = await Json(response);
        Assert.Equal(0, export.GetProperty("tracking").GetProperty("history").GetArrayLength());
        Assert.Equal(0, export.GetProperty("social").GetProperty("friendships").GetArrayLength());
    }

    [Fact]
    public async Task Deletion_NeedsARecentSignIn()
    {
        var person = await NewPersonAsync("Sem Pressa");
        using var client = fixture.Factory.CreateClient();

        using var old = await Send(client, HttpMethod.Post, "/api/v1/account/deletion", person.Subject, DateTimeOffset.UtcNow.AddMinutes(-10));
        using var missing = await Send(client, HttpMethod.Post, "/api/v1/account/deletion", person.Subject);

        Assert.Equal(HttpStatusCode.Unauthorized, old.StatusCode);
        Assert.Equal("recent_login_required", (await Json(old)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);
        using var me = await Send(client, HttpMethod.Get, "/api/v1/auth/me", person.Subject);
        Assert.Equal(JsonValueKind.Null, (await Json(me)).GetProperty("deletionScheduledFor").ValueKind);
    }

    [Fact]
    public async Task ADeactivatedAccount_IsBlockedForItsOwnerAndInvisibleToTheOthers_UntilItIsCancelled()
    {
        var ana = await NewPersonAsync("Ana Visível");
        var bia = await NewPersonAsync("Bia Vizinha");
        await SeedRichAccountAsync(ana, bia);
        using var client = fixture.Factory.CreateClient();

        using var scheduled = await Send(client, HttpMethod.Post, "/api/v1/account/deletion", ana.Subject, DateTimeOffset.UtcNow);
        Assert.Equal(HttpStatusCode.Accepted, scheduled.StatusCode);
        var date = (await Json(scheduled)).GetProperty("scheduledFor").GetDateTimeOffset();
        Assert.InRange(date, DateTimeOffset.UtcNow.AddDays(13.9), DateTimeOffset.UtcNow.AddDays(14.1));

        using var blocked = await Send(client, HttpMethod.Get, "/api/v1/tracking/history", ana.Subject);
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        Assert.Equal("account_pending_deletion", (await Json(blocked)).GetProperty("code").GetString());
        using var me = await Send(client, HttpMethod.Get, "/api/v1/auth/me", ana.Subject);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.NotEqual(JsonValueKind.Null, (await Json(me)).GetProperty("deletionScheduledFor").ValueKind);
        using var export = await Send(client, HttpMethod.Get, "/api/v1/account/export", ana.Subject);
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);

        using var profileOfAna = await Send(client, HttpMethod.Get, $"/api/v1/social/friends/{ana.AccountId}/profile", bia.Subject);
        Assert.Equal(HttpStatusCode.NotFound, profileOfAna.StatusCode);
        using var friendsOfBia = await Send(client, HttpMethod.Get, "/api/v1/social/friends", bia.Subject);
        Assert.Equal(0, (await Json(friendsOfBia)).GetProperty("items").GetArrayLength());

        using var cancelled = await Send(client, HttpMethod.Post, "/api/v1/account/deletion/cancel", ana.Subject);
        Assert.Equal(HttpStatusCode.NoContent, cancelled.StatusCode);
        using var again = await Send(client, HttpMethod.Get, "/api/v1/tracking/history", ana.Subject);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        using var profileBack = await Send(client, HttpMethod.Get, $"/api/v1/social/friends/{ana.AccountId}/profile", bia.Subject);
        Assert.Equal(HttpStatusCode.OK, profileBack.StatusCode);
        using var friendsBack = await Send(client, HttpMethod.Get, "/api/v1/social/friends", bia.Subject);
        Assert.Equal(1, (await Json(friendsBack)).GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task TheDefinitiveDeletion_ErasesPersonalDataAndAnonymizesPublicContent()
    {
        var ana = await NewPersonAsync("Ana Apagada");
        var bia = await NewPersonAsync("Bia Fica");
        var (publicMovie, privateMovie) = await SeedRichAccountAsync(ana, bia);
        using var client = fixture.Factory.CreateClient();
        using var scheduled = await Send(client, HttpMethod.Post, "/api/v1/account/deletion", ana.Subject, DateTimeOffset.UtcNow);
        Assert.Equal(HttpStatusCode.Accepted, scheduled.StatusCode);
        await using (var scope = Scope(out var context))
        {
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE user_accounts SET deletion_scheduled_for = now() - interval '1 hour' WHERE id = {ana.AccountId}");
        }

        PurgeDeletedAccountsResult result;
        await using (var scope = Scope(out _))
        {
            result = await scope.ServiceProvider.GetRequiredService<PurgeDeletedAccountsUseCase>()
                .ExecuteAsync(CancellationToken.None);
        }

        Assert.Equal(1, result.Purged);
        Assert.Empty(result.Failures);
        Assert.Contains(ana.Subject, fixture.Factory.IdentityRemover.Removed);
        await using (var scope = Scope(out var context))
        {
            var account = await context.UserAccounts.AsNoTracking().SingleAsync(item => item.Id == ana.AccountId);
            Assert.True(account.IsPurged);
            Assert.Null(account.SupabaseUserId);
            Assert.False(await context.UserProfiles.AnyAsync(item => item.AccountId == ana.AccountId));
            Assert.False(await context.TrackingRecords.AnyAsync(item => item.AccountId == ana.AccountId));
            Assert.False(await context.UserWatchlistTitles.AnyAsync(item => item.AccountId == ana.AccountId));
            Assert.False(await context.UserCustomLists.AnyAsync(item => item.AccountId == ana.AccountId));
            Assert.False(await context.UserNotifications.AnyAsync(item => item.AccountId == ana.AccountId));
            Assert.False(await context.FriendRelationships.AnyAsync(item => item.FirstAccountId == ana.AccountId || item.SecondAccountId == ana.AccountId));
            Assert.False(await context.SocialEvents.AnyAsync(item => item.ActorAccountId == ana.AccountId));
            Assert.False(await context.GamificationPreferences.AnyAsync(item => item.AccountId == ana.AccountId));
            Assert.False(await context.UserRatings.AnyAsync(item => item.AccountId == ana.AccountId && item.TargetId == privateMovie));
            Assert.False(await context.UserComments.AnyAsync(item => item.AccountId == ana.AccountId && item.TargetId == privateMovie));
            Assert.True(await context.UserRatings.AnyAsync(item => item.AccountId == ana.AccountId && item.TargetId == publicMovie));
            Assert.True(await context.UserComments.AnyAsync(item => item.AccountId == ana.AccountId && item.TargetId == publicMovie));
            var biaNotifications = await context.UserNotifications.AsNoTracking()
                .Where(item => item.AccountId == bia.AccountId).Select(item => item.Title).ToArrayAsync();
            Assert.Equal(["Estreia de hoje"], biaNotifications);
            Assert.True(await context.UserProfiles.AnyAsync(item => item.AccountId == bia.AccountId));
        }

        using var comments = await Send(client, HttpMethod.Get, $"/api/v1/comments/movie/{publicMovie}", bia.Subject);
        Assert.Equal(HttpStatusCode.OK, comments.StatusCode);
        var listed = (await Json(comments)).GetRawText();
        Assert.Contains("Final memorável.", listed);
        Assert.Contains(DisplayNamePolicy.Anonymous, listed);
        Assert.DoesNotContain("Ana Apagada", listed);
    }

    [Fact]
    public async Task APurgedAccountIsNeverPurgedTwice_AndTheAccountsThatAreNotDueAreLeftAlone()
    {
        var waiting = await NewPersonAsync("Ainda Espera");
        using var client = fixture.Factory.CreateClient();
        using var scheduled = await Send(client, HttpMethod.Post, "/api/v1/account/deletion", waiting.Subject, DateTimeOffset.UtcNow);
        Assert.Equal(HttpStatusCode.Accepted, scheduled.StatusCode);

        await using var scope = Scope(out var context);
        var result = await scope.ServiceProvider.GetRequiredService<PurgeDeletedAccountsUseCase>()
            .ExecuteAsync(CancellationToken.None);

        Assert.DoesNotContain(waiting.Subject, fixture.Factory.IdentityRemover.Removed);
        Assert.False((await context.UserAccounts.AsNoTracking().SingleAsync(item => item.Id == waiting.AccountId)).IsPurged);
        Assert.Empty(result.Failures);
    }
}
