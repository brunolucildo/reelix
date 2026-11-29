using Reelix.Api.Authentication;
using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Handlers;

/// <summary>Handler of <c>DELETE /api/v1/lists/{listId}/titles/{titleId}</c>.</summary>
internal static class RemoveCustomListTitleHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        RemoveCustomListTitleUseCase useCase,
        Guid listId,
        Guid titleId,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new RemoveCustomListTitleCommand(subjectId, listId, titleId),
            cancellationToken);
        return result.ListExists ? Results.NoContent() : throw new CustomListNotFoundError();
    }
}
