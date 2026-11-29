using Reelix.Api.Authentication;
using Reelix.Api.Tracking.Contracts;
using Reelix.Application.Tracking;

namespace Reelix.Api.Tracking.Handlers;

/// <summary>Handler of <c>PUT /api/v1/tracking/movies/{titleId}</c>.</summary>
internal static class MarkMovieWatchedHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        MarkMovieWatchedUseCase useCase,
        Guid titleId,
        MarkMovieWatchedRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new MarkMovieWatchedCommand(subjectId, titleId, request.WatchedAt),
            cancellationToken);
        return Results.Ok(TrackingHistoryEntryResponse.From(result.Entry));
    }
}
