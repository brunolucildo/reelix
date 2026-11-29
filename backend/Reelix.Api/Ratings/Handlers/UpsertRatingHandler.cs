using Reelix.Api.Authentication;
using Reelix.Api.Ratings.Contracts;
using Reelix.Application.Ratings;

namespace Reelix.Api.Ratings.Handlers;

/// <summary>Handler of <c>PUT /api/v1/ratings/{targetType}/{targetId}</c>.</summary>
internal static class UpsertRatingHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        UpsertRatingUseCase useCase,
        string targetType,
        Guid targetId,
        UpsertRatingRequest request,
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
            new UpsertRatingCommand(subjectId, targetId, type, request.Score, request.Audience, request.SeriesId),
            cancellationToken);
        return Results.Ok(RatingSummaryResponse.From(result.Summary));
    }
}
