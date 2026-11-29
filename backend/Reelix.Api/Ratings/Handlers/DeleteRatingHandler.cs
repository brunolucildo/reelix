using Reelix.Api.Authentication;
using Reelix.Application.Ratings;

namespace Reelix.Api.Ratings.Handlers;

/// <summary>Handler of <c>DELETE /api/v1/ratings/{targetType}/{targetId}</c>.</summary>
internal static class DeleteRatingHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        DeleteRatingUseCase useCase,
        string targetType,
        Guid targetId,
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

        await useCase.ExecuteAsync(new DeleteRatingCommand(subjectId, targetId, type), cancellationToken);
        return Results.NoContent();
    }
}
