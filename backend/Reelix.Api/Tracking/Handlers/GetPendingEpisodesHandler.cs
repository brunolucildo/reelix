using Reelix.Api.Authentication;
using Reelix.Api.Tracking.Contracts;
using Reelix.Application.Tracking;

namespace Reelix.Api.Tracking.Handlers;

/// <summary>Handler of <c>GET /api/v1/tracking/series/{seriesId}/seasons/{seasonNumber}/episodes/pending</c>.</summary>
internal static class GetPendingEpisodesHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetPendingEpisodesUseCase useCase,
        Guid seriesId,
        int seasonNumber,
        string provider = "tmdb",
        CancellationToken cancellationToken = default)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var parsedProvider = TrackingRouteParameters.Provider(provider);
        var result = await useCase.ExecuteAsync(
            new GetPendingEpisodesQuery(subjectId, seriesId, seasonNumber, parsedProvider),
            cancellationToken);
        return Results.Ok(PendingEpisodeResponse.From(result.Episodes));
    }
}
