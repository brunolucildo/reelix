using Reelix.Api.Authentication;
using Reelix.Application.Ratings;

namespace Reelix.Api.Ratings.Handlers;

/// <summary>Handler of <c>DELETE /api/v1/comments/{commentId}</c>.</summary>
internal static class DeleteCommentHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        DeleteCommentUseCase useCase,
        Guid commentId,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new DeleteCommentCommand(subjectId, commentId), cancellationToken);
        return result.Deleted ? Results.NoContent() : Results.NotFound();
    }
}
