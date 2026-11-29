using Reelix.Application.Authentication;

namespace Reelix.Application.Ratings;

/// <summary>
/// <c>POST /comments/{id}/reveal</c>: the full text of a published comment, rechecking its audience
/// (public, or the caller's own). It never writes: without an account only public comments show.
/// </summary>
public sealed class RevealCommentUseCase(
    IUserAccountRepository accounts,
    ICommentReader comments)
{
    public async Task<RevealCommentResult> ExecuteAsync(
        RevealCommentQuery query,
        CancellationToken cancellationToken)
    {
        ReviewTargets.RequireComment(query.CommentId);
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        var comment = await comments.FindRevealableAsync(account?.Id ?? Guid.Empty, query.CommentId, cancellationToken);
        return new RevealCommentResult(comment is null ? null : new RevealedComment(comment.Id, comment.Content));
    }
}
