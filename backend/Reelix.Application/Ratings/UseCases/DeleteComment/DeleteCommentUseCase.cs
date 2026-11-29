using Reelix.Application.Authentication;

namespace Reelix.Application.Ratings;

/// <summary><c>DELETE /comments/{id}</c>: the caller deletes one of their comments.</summary>
public sealed class DeleteCommentUseCase(
    IUserAccountRepository accounts,
    ICommentStore comments)
{
    public async Task<DeleteCommentResult> ExecuteAsync(
        DeleteCommentCommand command,
        CancellationToken cancellationToken)
    {
        ReviewTargets.RequireComment(command.CommentId);
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        return new DeleteCommentResult(
            await comments.DeleteOwnAsync(account.Id, command.CommentId, cancellationToken));
    }
}
