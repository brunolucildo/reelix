using Microsoft.EntityFrameworkCore;
using Reelix.Application.Moderation;
using Reelix.Application.Social;
using Reelix.Application.Users;
using Reelix.Domain.Moderation;
using Reelix.Domain.Ratings;

namespace Reelix.Infrastructure.Persistence.Ratings;

/// <summary>
/// Ratings' side of the reports on comments (spec 0030): a published public comment of someone else is
/// reportable, and the owner hides it by blocking it (a state an edit by the author keeps).
/// </summary>
public sealed class CommentReportTarget(ReelixDbContext dbContext, TimeProvider clock)
    : IReportTargetReader, IReportedContentModerator
{
    public ReportTargetType TargetType => ReportTargetType.Comment;

    public async Task<ReportableContent?> FindVisibleToAsync(
        Guid reporterAccountId,
        Guid targetId,
        CancellationToken cancellationToken)
    {
        var comment = await dbContext.UserComments.AsNoTracking()
            .Where(item => item.Id == targetId &&
                           item.AccountId != reporterAccountId &&
                           item.Audience == ReviewAudience.Public &&
                           item.ModerationStatus == CommentModerationStatus.Published)
            .Select(item => new { item.AccountId, item.Content })
            .SingleOrDefaultAsync(cancellationToken);
        return comment is null ? null : new ReportableContent(comment.AccountId, comment.Content);
    }

    public Task<string?> DescribeCurrentAsync(Guid targetId, CancellationToken cancellationToken) =>
        dbContext.UserComments.AsNoTracking()
            .Where(item => item.Id == targetId)
            .Select(item => (string?)item.Content)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> HideAsync(Guid targetId, CancellationToken cancellationToken)
    {
        var comment = await dbContext.UserComments.SingleOrDefaultAsync(item => item.Id == targetId, cancellationToken);
        if (comment is null)
        {
            return false;
        }

        comment.Hide(clock.GetUtcNow());
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}

/// <summary>
/// Ratings' side of the reports on ratings (spec 0030): a public rating is reportable only where another
/// person can see it today, in the activity of a friend who shares ratings with friends. The owner hides
/// it by making it private for good.
/// </summary>
public sealed class RatingReportTarget(
    ReelixDbContext dbContext,
    IFriendDirectory friends,
    IUserProfileDirectory profiles,
    TimeProvider clock) : IReportTargetReader, IReportedContentModerator
{
    public ReportTargetType TargetType => ReportTargetType.Rating;

    public async Task<ReportableContent?> FindVisibleToAsync(
        Guid reporterAccountId,
        Guid targetId,
        CancellationToken cancellationToken)
    {
        var rating = await dbContext.UserRatings.AsNoTracking()
            .Where(item => item.Id == targetId &&
                           item.AccountId != reporterAccountId &&
                           item.Audience == ReviewAudience.Public)
            .Select(item => new { item.AccountId, item.Value, item.UpdatedAt })
            .SingleOrDefaultAsync(cancellationToken);
        if (rating is null)
        {
            return null;
        }

        var accepted = await friends.GetAcceptedFriendIdsAsync(reporterAccountId, cancellationToken);
        if (!accepted.Contains(rating.AccountId))
        {
            return null;
        }

        var card = (await profiles.GetCardsAsync([rating.AccountId], cancellationToken)).GetValueOrDefault(rating.AccountId);
        if (card is null || !card.Ratings.Shared ||
            (card.Ratings.Since is { } since && rating.UpdatedAt < since))
        {
            return null;
        }

        return new ReportableContent(rating.AccountId, $"Nota {rating.Value:0.0}");
    }

    public Task<string?> DescribeCurrentAsync(Guid targetId, CancellationToken cancellationToken) =>
        dbContext.UserRatings.AsNoTracking()
            .Where(item => item.Id == targetId)
            .Select(item => (string?)("Nota " + item.Value.ToString()))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> HideAsync(Guid targetId, CancellationToken cancellationToken)
    {
        var rating = await dbContext.UserRatings.SingleOrDefaultAsync(item => item.Id == targetId, cancellationToken);
        if (rating is null)
        {
            return false;
        }

        rating.Hide(clock.GetUtcNow());
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
