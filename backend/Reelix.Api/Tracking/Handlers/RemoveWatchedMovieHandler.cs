using Reelix.Api.Authentication;
using Reelix.Application.Tracking;

namespace Reelix.Api.Tracking.Handlers;

/// <summary>Handler of <c>DELETE /api/v1/tracking/movies/{titleId}</c>.</summary>
internal static class RemoveWatchedMovieHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        RemoveWatchedMovieUseCase useCase,
        Guid titleId,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        await useCase.ExecuteAsync(new RemoveWatchedMovieCommand(subjectId, titleId), cancellationToken);
        return Results.NoContent();
    }
}
