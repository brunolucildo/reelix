using Reelix.Api.Authentication;
using Reelix.Application.Tracking;

namespace Reelix.Api.Tracking.Handlers;

/// <summary>Handler of <c>DELETE /api/v1/tracking/series/{seriesId}/episodes/{episodeId}</c>.</summary>
internal static class RemoveWatchedEpisodeHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        RemoveWatchedEpisodeUseCase useCase,
        Guid seriesId,
        Guid episodeId,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        await useCase.ExecuteAsync(
            new RemoveWatchedEpisodeCommand(subjectId, seriesId, episodeId),
            cancellationToken);
        return Results.NoContent();
    }
}
