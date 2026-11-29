using Reelix.Api.Authentication;
using Reelix.Api.Lists.Contracts;
using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Handlers;

/// <summary>Handler of <c>POST /api/v1/lists</c>.</summary>
internal static class CreateCustomListHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        CreateCustomListUseCase useCase,
        CreateCustomListRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new CreateCustomListCommand(subjectId, new CustomListDraft(request.Name, request.Description)),
            cancellationToken);
        return Results.Created($"/api/v1/lists/{result.List.Id}", CustomListSummaryResponse.From(result.List));
    }
}
