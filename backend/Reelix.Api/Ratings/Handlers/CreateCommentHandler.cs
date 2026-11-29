using Reelix.Api.Authentication;
using Reelix.Api.Ratings.Contracts;
using Reelix.Application.Ratings;

namespace Reelix.Api.Ratings.Handlers;

/// <summary>Handler of <c>POST /api/v1/comments/{targetType}/{targetId}</c>.</summary>
internal static class CreateCommentHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        CreateCommentUseCase useCase,
        string targetType,
        Guid targetId,
        CommentRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        if (!RatingTargetTypes.TryParse(targetType, out var type))
        {
            return RatingTargetTypes.Invalid();
        }

        var result = await useCase.ExecuteAsync(
            new CreateCommentCommand(
                subjectId,
                targetId,
                type,
                request.Content,
                request.ContainsSpoiler,
                request.Audience,
                request.RequestAutomatedAnalysis,
                request.SeriesId),
            cancellationToken);
        return Results.Created(
            $"/api/v1/comments/{targetType}/{targetId}",
            CommentResponse.From(result.Comment));
    }
}
