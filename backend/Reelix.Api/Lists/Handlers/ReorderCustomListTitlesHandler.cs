using Reelix.Api.Authentication;
using Reelix.Api.Lists.Contracts;
using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Handlers;

/// <summary>Handler of <c>PUT /api/v1/lists/{listId}/titles/order</c>.</summary>
internal static class ReorderCustomListTitlesHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        ReorderCustomListTitlesUseCase useCase,
        Guid listId,
        ReorderTitlesRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new ReorderCustomListTitlesCommand(subjectId, listId, request.TitleIds),
            cancellationToken);
        return result.Outcome switch
        {
            ListReorderResult.Updated => Results.NoContent(),
            ListReorderResult.ListNotFound => throw new CustomListNotFoundError(),
            _ => throw new CustomListChangedError(),
        };
    }
}
