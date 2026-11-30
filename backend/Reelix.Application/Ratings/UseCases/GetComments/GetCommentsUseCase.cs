using Reelix.Application.Authentication;
using Reelix.Application.Common;
using Reelix.Application.Moderation;
using Reelix.Application.Users;

namespace Reelix.Application.Ratings;

/// <summary>
/// <c>GET /comments/{type}/{id}</c>: the comments of a target the caller may see (published and
/// public, or their own), with author and masking resolved by <see cref="CommentItems"/>. It
/// never writes: without an account nothing is the caller's own.
/// </summary>
public sealed class GetCommentsUseCase(
    IUserAccountRepository accounts,
    ReviewTargets targets,
    ICommentReader comments,
    IUserProfileDirectory profiles,
    IBlockDirectory blocks)
{
    public async Task<GetCommentsResult> ExecuteAsync(
        GetCommentsQuery query,
        CancellationToken cancellationToken)
    {
        PageRequest.Validate(query.Page, query.PageSize, PagePolicy.Ratings);
        await targets.ValidateAsync(query.TargetId, query.TargetType, query.SeriesId, cancellationToken);
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        var viewerId = account?.Id ?? Guid.Empty;
        IReadOnlySet<Guid> hidden = viewerId == Guid.Empty
            ? new HashSet<Guid>()
            : await blocks.GetBlockedWithAsync(viewerId, cancellationToken);
        var page = await comments.GetListedPageAsync(
            viewerId,
            hidden,
            query.TargetId,
            query.TargetType.ToDomain(),
            query.Page,
            query.PageSize,
            cancellationToken);
        var authors = await profiles.GetCardsAsync(
            page.Items.Select(comment => comment.AccountId).ToArray(),
            cancellationToken);
        var items = page.Items
            .Select(comment => CommentItems.Listed(
                comment,
                viewerId,
                authors.GetValueOrDefault(comment.AccountId)))
            .ToArray();
        return new GetCommentsResult(new PagedComments(items, query.Page, query.PageSize, page.TotalCount));
    }
}
