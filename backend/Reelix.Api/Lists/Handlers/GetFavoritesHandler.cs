using Reelix.Api.Authentication;
using Reelix.Api.Lists.Contracts;
using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Handlers;

/// <summary>Handler of <c>GET /api/v1/favorites</c>.</summary>
internal static class GetFavoritesHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetFavoritesUseCase useCase,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new GetFavoritesQuery(subjectId, page, pageSize), cancellationToken);
        return Results.Ok(PagedTitleListResponse.From(result.Favorites));
    }
}
