using Reelix.Api.Authentication;
using Reelix.Api.Lists.Contracts;
using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Handlers;

/// <summary>Handler of <c>PUT /api/v1/lists/{listId}/titles/{titleId}</c>.</summary>
internal static class AddCustomListTitleHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        AddCustomListTitleUseCase useCase,
        Guid listId,
        Guid titleId,
        TitleMutationRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new AddCustomListTitleCommand(subjectId, listId, titleId, request.ContentType),
            cancellationToken);
        return result.Outcome == ListItemAddResult.ListNotFound
            ? throw new CustomListNotFoundError()
            : Results.Ok(new MutationResult(result.Outcome == ListItemAddResult.Added));
    }
}
