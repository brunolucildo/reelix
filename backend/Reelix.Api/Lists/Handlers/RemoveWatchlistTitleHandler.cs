using Reelix.Api.Authentication;
using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Handlers;

/// <summary>Handler of <c>DELETE /api/v1/watchlist/{titleId}</c>.</summary>
internal static class RemoveWatchlistTitleHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        RemoveWatchlistTitleUseCase useCase,
        Guid titleId,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        await useCase.ExecuteAsync(new RemoveWatchlistTitleCommand(subjectId, titleId), cancellationToken);
        return Results.NoContent();
    }
}
