using Reelix.Api.Authentication;
using Reelix.Api.Tracking.Contracts;
using Reelix.Application.Tracking;

namespace Reelix.Api.Tracking.Handlers;

/// <summary>Handler of <c>GET /api/v1/tracking/series</c>.</summary>
internal static class GetTrackedSeriesHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetTrackedSeriesUseCase useCase,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new GetTrackedSeriesQuery(subjectId, page, pageSize),
            cancellationToken);
        return Results.Ok(TrackingPageResponse<TrackedSeriesResponse>.From(
            result.Series,
            TrackedSeriesResponse.From));
    }
}
