using Reelix.Api.Authentication;
using Reelix.Api.Tracking.Contracts;
using Reelix.Application.Tracking;

namespace Reelix.Api.Tracking.Handlers;

/// <summary>Handler of <c>GET /api/v1/tracking/series/{seriesId}/progress</c>.</summary>
internal static class GetSeriesProgressHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetSeriesProgressUseCase useCase,
        Guid seriesId,
        string provider = "tmdb",
        CancellationToken cancellationToken = default)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var parsedProvider = TrackingRouteParameters.Provider(provider);
        var result = await useCase.ExecuteAsync(
            new GetSeriesProgressQuery(subjectId, seriesId, parsedProvider),
            cancellationToken);
        return Results.Ok(SeriesProgressResponse.From(result.Progress));
    }
}
