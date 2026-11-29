using Reelix.Api.Authentication;
using Reelix.Api.Tracking.Contracts;
using Reelix.Application.Tracking;

namespace Reelix.Api.Tracking.Handlers;

/// <summary>Handler of <c>PUT /api/v1/tracking/series/{seriesId}/episodes/{episodeId}</c>.</summary>
internal static class MarkEpisodeWatchedHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        MarkEpisodeWatchedUseCase useCase,
        Guid seriesId,
        Guid episodeId,
        MarkEpisodeWatchedRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new MarkEpisodeWatchedCommand(subjectId, seriesId, episodeId, request.WatchedAt),
            cancellationToken);
        return Results.Ok(TrackingHistoryEntryResponse.From(result.Entry));
    }
}
