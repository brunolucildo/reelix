using Reelix.Api.Authentication;
using Reelix.Api.Lists.Contracts;
using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Handlers;

/// <summary>Handler of <c>GET /api/v1/lists/{listId}</c>.</summary>
internal static class GetCustomListHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetCustomListUseCase useCase,
        Guid listId,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new GetCustomListQuery(subjectId, listId, page, pageSize),
            cancellationToken);
        return Results.Ok(CustomListDataResponse.From(result.List ?? throw new CustomListNotFoundError()));
    }
}
