using Reelix.Api.Authentication;
using Reelix.Api.Lists.Contracts;
using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Handlers;

/// <summary>Handler of <c>GET /api/v1/lists</c>.</summary>
internal static class GetCustomListsHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetCustomListsUseCase useCase,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new GetCustomListsQuery(subjectId, page, pageSize), cancellationToken);
        return Results.Ok(PagedCustomListsResponse.From(result.Lists));
    }
}
