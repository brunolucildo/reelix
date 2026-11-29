using Reelix.Application.Authentication;

namespace Reelix.Application.Ratings;

/// <summary><c>PUT /comments/{id}</c>: the caller edits one of their comments; analysis restarts as on creation.</summary>
public sealed class UpdateCommentUseCase(
    IUserAccountRepository accounts,
    ICommentStore comments,
    ICommentModerationConfiguration moderation,
    TimeProvider clock)
{
    public async Task<UpdateCommentResult> ExecuteAsync(
        UpdateCommentCommand command,
        CancellationToken cancellationToken)
    {
        ReviewTargets.RequireComment(command.CommentId);
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        var comment = await comments.FindOwnAsync(account.Id, command.CommentId, cancellationToken);
        if (comment is null)
        {
            return new UpdateCommentResult(null);
        }

        comment.Update(
            command.Content,
            command.ContainsSpoiler,
            command.Audience.ToDomain(),
            command.RequestAutomatedAnalysis,
            moderation.IsEnabled,
            clock.GetUtcNow());
        await comments.SaveAsync(cancellationToken);
        return new UpdateCommentResult(CommentItems.Written(comment));
    }
}
