using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reelix.Application.Errors;
using Reelix.Application.Ratings;
using Reelix.Domain.Catalog;
using Reelix.Domain.Ratings;

namespace Reelix.UnitTests.Characterization;

/// <summary>
/// Batch 0 of spec 0016 for the comment moderation worker over PostgreSQL: a batch claims at most
/// five pending comments in creation order with a two-minute lease, a classifier failure (HTTP,
/// invalid JSON or timeout) is recorded with a new attempt one minute later, and the third failure
/// publishes the comment as a possible spoiler. Recorded on the code before the refactoring; the
/// only line that follows the refactoring is the one that runs a batch.
/// </summary>
[Trait("Category", "Integration")]
[Collection(PostgresCharacterizationCollection.Name)]
public sealed class CommentModerationCharacterizationTests(PostgresCharacterizationFixture fixture)
    : CharacterizationTestBase(fixture)
{
    [Fact]
    public async Task Batch_ClaimsFiveInOrderAndRetriesFailuresUntilTheThirdAttempt()
    {
        var classifier = new ScriptedClassifier();
        await using var factory = Fixture.PushEnabled.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ICommentSpoilerClassifier>();
                services.AddSingleton<ICommentSpoilerClassifier>(classifier);
            }));
        var account = await Fixture.CreateAccountAsync();
        var comments = await SeedPendingCommentsAsync(account.AccountId, 7);
        classifier.Order.AddRange(comments);
        classifier.Script(comments[0], () => throw Failure(ExternalDependencyFailure.Unavailable, new HttpRequestException("down")));
        classifier.Script(comments[1], () => new SpoilerClassification(true, 0.9m, "Revela o final."));
        classifier.Script(comments[2], () => throw Failure(ExternalDependencyFailure.BadResponse, new JsonException("bad")));
        classifier.Script(comments[3], () => throw Failure(ExternalDependencyFailure.Timeout, new TimeoutException("slow")));
        var start = Clock.GetUtcNow();

        await RunBatchAsync(factory.Services);

        Assert.Equal(comments.Take(5), classifier.Seen);
        var afterFirst = await LoadAsync(comments);
        Assert.Equal((CommentModerationStatus.Pending, false, 1, start.AddMinutes(1)), afterFirst[0]);
        Assert.Equal((CommentModerationStatus.Published, true, 0, (DateTimeOffset?)null), afterFirst[1]);
        Assert.Equal((CommentModerationStatus.Pending, false, 1, start.AddMinutes(1)), afterFirst[2]);
        Assert.Equal((CommentModerationStatus.Pending, false, 1, start.AddMinutes(1)), afterFirst[3]);
        Assert.Equal((CommentModerationStatus.Published, false, 0, (DateTimeOffset?)null), afterFirst[4]);
        Assert.Equal((CommentModerationStatus.Pending, false, 0, (DateTimeOffset?)null), afterFirst[5]);

        classifier.Seen.Clear();
        Clock.Advance(TimeSpan.FromSeconds(30));
        await RunBatchAsync(factory.Services);
        Assert.Equal(comments.Skip(5), classifier.Seen);

        for (var attempt = 2; attempt <= 3; attempt++)
        {
            classifier.Seen.Clear();
            Clock.Advance(TimeSpan.FromMinutes(1));
            await RunBatchAsync(factory.Services);
            Assert.Equal([comments[0], comments[2], comments[3]], classifier.Seen);
        }

        var final = await LoadAsync(comments);
        Assert.All(new[] { final[0], final[2], final[3] }, state =>
            Assert.Equal((CommentModerationStatus.Published, true, 3, (DateTimeOffset?)null), state));
        classifier.Seen.Clear();
        Clock.Advance(TimeSpan.FromMinutes(5));
        await RunBatchAsync(factory.Services);
        Assert.Empty(classifier.Seen);
    }

    /// <summary>
    /// A provider failure as the classifier adapter reports it (spec 0016, R8): before the
    /// refactoring the adapter let the raw HTTP, JSON and timeout exceptions escape.
    /// </summary>
    private static CommentClassificationFailedException Failure(ExternalDependencyFailure kind, Exception cause) =>
        new(kind, cause);

    /// <summary>Runs one moderation batch the way the worker does: one scope, one call.</summary>
    private static async Task RunBatchAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ProcessCommentModerationUseCase>()
            .ExecuteAsync(new ProcessCommentModerationCommand(), CancellationToken.None);
    }

    private async Task<List<Guid>> SeedPendingCommentsAsync(Guid accountId, int count)
    {
        await using var dbContext = Fixture.CreateDbContext();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE public.user_comments SET moderation_status = 'published' WHERE moderation_status = 'pending'");
        var movie = ExternalCatalogReference.Create("tmdb", Guid.NewGuid().ToString("N"), "movie", Clock.GetUtcNow());
        dbContext.ExternalCatalogReferences.Add(movie);
        await dbContext.SaveChangesAsync();
        var ids = new List<Guid>();
        for (var index = 0; index < count; index++)
        {
            var comment = UserComment.Create(
                accountId,
                movie.Id,
                ReviewTargetType.Movie,
                null,
                $"Comentário {index}",
                false,
                ReviewAudience.Public,
                requestAutomatedAnalysis: true,
                automatedAnalysisEnabled: true,
                Clock.GetUtcNow().AddSeconds(index));
            dbContext.UserComments.Add(comment);
            ids.Add(comment.Id);
        }

        await dbContext.SaveChangesAsync();
        return ids;
    }

    private async Task<List<(CommentModerationStatus, bool, int, DateTimeOffset?)>> LoadAsync(IReadOnlyList<Guid> ids)
    {
        await using var dbContext = Fixture.CreateDbContext();
        var rows = await dbContext.UserComments.AsNoTracking().Where(item => ids.Contains(item.Id)).ToListAsync();
        return ids
            .Select(id => rows.Single(item => item.Id == id))
            .Select(item => (item.ModerationStatus, item.PossibleSpoiler, item.ModerationAttempts,
                item.ModerationStatus == CommentModerationStatus.Pending ? item.ModerationLeaseUntil : null))
            .ToList();
    }

    private sealed class ScriptedClassifier : ICommentSpoilerClassifier
    {
        private readonly Dictionary<Guid, Func<SpoilerClassification>> _scripts = [];

        /// <summary>The comment ids in seeding order; the content "Comentário N" points to entry N.</summary>
        public List<Guid> Order { get; } = [];

        public List<Guid> Seen { get; } = [];

        public void Script(Guid commentId, Func<SpoilerClassification> answer) =>
            _scripts[commentId] = answer;

        public Task<SpoilerClassification> ClassifyAsync(string content, CancellationToken cancellationToken)
        {
            var index = int.Parse(content["Comentário ".Length..], System.Globalization.CultureInfo.InvariantCulture);
            var id = Order[index];
            Seen.Add(id);
            return Task.FromResult(_scripts.TryGetValue(id, out var answer)
                ? answer()
                : new SpoilerClassification(false, 0.1m, "Sem spoiler."));
        }
    }
}
