using Reelix.Api.Authentication;
using Reelix.Api.Ratings.Contracts;
using Reelix.Application.Ratings;

namespace Reelix.Api.Ratings.Handlers;

/// <summary>Handler of <c>POST /api/v1/comments/{commentId}/reveal</c>.</summary>
internal static class RevealCommentHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        RevealCommentUseCase useCase,
        Guid commentId,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new RevealCommentQuery(subjectId, commentId), cancellationToken);
        return result.Comment is null ? Results.NotFound() : Results.Ok(RevealedCommentResponse.From(result.Comment));
    }
}
