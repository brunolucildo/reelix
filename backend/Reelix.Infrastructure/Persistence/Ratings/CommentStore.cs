using Microsoft.EntityFrameworkCore;
using Reelix.Application.Ratings;
using Reelix.Domain.Ratings;

namespace Reelix.Infrastructure.Persistence.Ratings;

/// <summary>
/// Persists comments and reads the ones a viewer may see. Visibility is the Domain rule
/// (<see cref="CommentVisibility"/>) applied as a query expression, because the listing is paged.
/// </summary>
public sealed class CommentStore(ReelixDbContext dbContext) : ICommentStore, ICommentReader
{
    public async Task AddAsync(UserComment comment, CancellationToken cancellationToken)
    {
        dbContext.UserComments.Add(comment);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<UserComment?> FindOwnAsync(Guid accountId, Guid commentId, CancellationToken cancellationToken) =>
        dbContext.UserComments.SingleOrDefaultAsync(
            comment => comment.Id == commentId && comment.AccountId == accountId,
            cancellationToken);

    public Task SaveAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public async Task<bool> DeleteOwnAsync(Guid accountId, Guid commentId, CancellationToken cancellationToken) =>
        await dbContext.UserComments
            .Where(comment => comment.Id == commentId && comment.AccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<StoredPage<UserComment>> GetListedPageAsync(
        Guid viewerAccountId,
        IReadOnlyCollection<Guid> hiddenAuthorIds,
        Guid targetId,
        ReviewTargetType targetType,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var hidden = hiddenAuthorIds.ToArray();
        var comments = dbContext.UserComments
            .AsNoTracking()
            .Where(comment => comment.TargetId == targetId && comment.TargetType == targetType)
            .Where(CommentVisibility.ListedTo(viewerAccountId))
            .Where(comment => !hidden.Contains(comment.AccountId));
        var totalCount = await comments.CountAsync(cancellationToken);
        var items = await comments
            .OrderByDescending(comment => comment.CreatedAt)
            .ThenByDescending(comment => comment.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(cancellationToken);
        return new StoredPage<UserComment>(items, totalCount);
    }

    public Task<UserComment?> FindRevealableAsync(
        Guid viewerAccountId,
        Guid commentId,
        CancellationToken cancellationToken) =>
        dbContext.UserComments
            .AsNoTracking()
            .Where(comment => comment.Id == commentId)
            .Where(CommentVisibility.RevealableTo(viewerAccountId))
            .SingleOrDefaultAsync(cancellationToken);
}
