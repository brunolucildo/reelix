using Reelix.Api.Authentication;
using Reelix.Api.Lists.Contracts;
using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Handlers;

/// <summary>Handler of <c>GET /api/v1/watchlist</c>.</summary>
internal static class GetWatchlistHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetWatchlistUseCase useCase,
        int page = 1,
        int pageSize = 20,
        bool oldestFirst = false,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new GetWatchlistQuery(subjectId, page, pageSize, oldestFirst),
            cancellationToken);
        return Results.Ok(PagedTitleListResponse.From(result.Watchlist));
    }
}
