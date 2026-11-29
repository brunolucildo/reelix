using Reelix.Application.Authentication;
using Reelix.Domain.Ratings;

namespace Reelix.Application.Ratings;

/// <summary>
/// <c>POST /comments/{type}/{id}</c>: the caller comments on a catalog target. Automated spoiler
/// analysis is queued only when requested and configured on the server.
/// </summary>
public sealed class CreateCommentUseCase(
    IUserAccountRepository accounts,
    ReviewTargets targets,
    ICommentStore comments,
    ICommentModerationConfiguration moderation,
    TimeProvider clock)
{
    public async Task<CreateCommentResult> ExecuteAsync(
        CreateCommentCommand command,
        CancellationToken cancellationToken)
    {
        await targets.ValidateAsync(command.TargetId, command.TargetType, command.SeriesId, cancellationToken);
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        var comment = UserComment.Create(
            account.Id,
            command.TargetId,
            command.TargetType.ToDomain(),
            command.SeriesId,
            command.Content,
            command.ContainsSpoiler,
            command.Audience.ToDomain(),
            command.RequestAutomatedAnalysis,
            moderation.IsEnabled,
            clock.GetUtcNow());
        await comments.AddAsync(comment, cancellationToken);
        return new CreateCommentResult(CommentItems.Written(comment));
    }
}
