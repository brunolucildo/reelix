using Reelix.Api.Authentication;
using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Handlers;

/// <summary>Handler of <c>DELETE /api/v1/lists/{listId}</c>.</summary>
internal static class DeleteCustomListHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        DeleteCustomListUseCase useCase,
        Guid listId,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        await useCase.ExecuteAsync(new DeleteCustomListCommand(subjectId, listId), cancellationToken);
        return Results.NoContent();
    }
}
