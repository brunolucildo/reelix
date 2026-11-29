using Reelix.Api.Authentication;
using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Handlers;

/// <summary>Handler of <c>DELETE /api/v1/favorites/{titleId}</c>.</summary>
internal static class RemoveFavoriteHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        RemoveFavoriteUseCase useCase,
        Guid titleId,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        await useCase.ExecuteAsync(new RemoveFavoriteCommand(subjectId, titleId), cancellationToken);
        return Results.NoContent();
    }
}
