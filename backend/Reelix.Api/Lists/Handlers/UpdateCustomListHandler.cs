using Reelix.Api.Authentication;
using Reelix.Api.Lists.Contracts;
using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Handlers;

/// <summary>Handler of <c>PUT /api/v1/lists/{listId}</c>.</summary>
internal static class UpdateCustomListHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        UpdateCustomListUseCase useCase,
        Guid listId,
        UpdateCustomListRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new UpdateCustomListCommand(subjectId, listId, new CustomListDraft(request.Name, request.Description)),
            cancellationToken);
        return Results.Ok(CustomListSummaryResponse.From(result.List ?? throw new CustomListNotFoundError()));
    }
}
