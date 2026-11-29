using Reelix.Api.Authentication;
using Reelix.Api.Ratings.Contracts;
using Reelix.Application.Ratings;

namespace Reelix.Api.Ratings.Handlers;

/// <summary>Handler of <c>GET /api/v1/ratings/mine</c>.</summary>
internal static class GetOwnRatingsHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetOwnRatingsUseCase useCase,
        int? page,
        int? pageSize,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new GetOwnRatingsQuery(subjectId, page ?? 1, pageSize ?? 20),
            cancellationToken);
        return Results.Ok(OwnRatingsPageResponse.From(result.Ratings));
    }
}
