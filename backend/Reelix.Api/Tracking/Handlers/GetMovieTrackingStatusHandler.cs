using Reelix.Api.Authentication;
using Reelix.Application.Tracking;

namespace Reelix.Api.Tracking.Handlers;

/// <summary>Handler of <c>GET /api/v1/tracking/movies/{titleId}</c>.</summary>
internal static class GetMovieTrackingStatusHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetMovieTrackingStatusUseCase useCase,
        Guid titleId,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new GetMovieTrackingStatusQuery(subjectId, titleId),
            cancellationToken);
        return Results.Ok(result.IsWatched);
    }
}
