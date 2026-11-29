using Reelix.Api.Authentication;
using Reelix.Api.Ratings.Contracts;
using Reelix.Application.Ratings;

namespace Reelix.Api.Ratings.Handlers;

/// <summary>Handler of <c>GET /api/v1/ratings/{targetType}/{targetId}</c>.</summary>
internal static class GetRatingSummaryHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetRatingSummaryUseCase useCase,
        string targetType,
        Guid targetId,
        Guid? seriesId,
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
            new GetRatingSummaryQuery(subjectId, targetId, type, seriesId),
            cancellationToken);
        return Results.Ok(RatingSummaryResponse.From(result.Summary));
    }
}
