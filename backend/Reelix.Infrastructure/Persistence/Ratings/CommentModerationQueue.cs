using System.Data;
using Microsoft.EntityFrameworkCore;
using Reelix.Application.Ratings;

namespace Reelix.Infrastructure.Persistence.Ratings;

/// <summary>
/// The moderation queue over <c>user_comments</c>: the claim locks pending rows with
/// <c>FOR UPDATE SKIP LOCKED</c> so concurrent workers never take the same comment.
/// </summary>
public sealed class CommentModerationQueue(ReelixDbContext dbContext) : ICommentModerationQueue
{
    public async Task<IReadOnlyList<ModerationWorkItem>> ClaimAsync(
        int batchSize,
        DateTimeOffset now,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken)
    {
        if (batchSize is < 1 or > 50 || leaseDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(batchSize));
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);
        var candidates = await dbContext.UserComments
            .FromSqlInterpolated(
                $"""
                SELECT * FROM public.user_comments
                WHERE moderation_status = 'pending'
                  AND automated_analysis_requested = TRUE
                  AND (moderation_lease_until IS NULL OR moderation_lease_until <= {now})
                ORDER BY created_at, id
                LIMIT {batchSize}
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(cancellationToken);

        var workItems = new List<ModerationWorkItem>(candidates.Count);
        foreach (var comment in candidates)
        {
            var leaseId = Guid.NewGuid();
            if (comment.TryClaimModeration(leaseId, now.Add(leaseDuration), now))
            {
                workItems.Add(new ModerationWorkItem(
                    comment.Id,
                    comment.Content,
                    comment.ModerationVersion,
                    leaseId));
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return workItems;
    }

    public async Task CompleteAsync(
        ModerationWorkItem workItem,
        bool possibleSpoiler,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var comment = await dbContext.UserComments.SingleOrDefaultAsync(
            item => item.Id == workItem.CommentId,
            cancellationToken);
        if (comment is null)
        {
            return;
        }

        comment.CompleteModeration(workItem.Version, workItem.LeaseId, possibleSpoiler, now);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task FailAsync(
        ModerationWorkItem workItem,
        int maxAttempts,
        DateTimeOffset retryAfter,
        CancellationToken cancellationToken)
    {
        var comment = await dbContext.UserComments.SingleOrDefaultAsync(
            item => item.Id == workItem.CommentId,
            cancellationToken);
        if (comment is null)
        {
            return;
        }

        comment.RecordModerationFailure(workItem.Version, workItem.LeaseId, maxAttempts, retryAfter);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
