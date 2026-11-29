using Reelix.Api.Authentication;
using Reelix.Api.Ratings.Contracts;
using Reelix.Application.Ratings;

namespace Reelix.Api.Ratings.Handlers;

/// <summary>Handler of <c>PUT /api/v1/comments/{commentId}</c>.</summary>
internal static class UpdateCommentHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        UpdateCommentUseCase useCase,
        Guid commentId,
        CommentRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new UpdateCommentCommand(
                subjectId,
                commentId,
                request.Content,
                request.ContainsSpoiler,
                request.Audience,
                request.RequestAutomatedAnalysis),
            cancellationToken);
        return result.Comment is null ? Results.NotFound() : Results.Ok(CommentResponse.From(result.Comment));
    }
}
