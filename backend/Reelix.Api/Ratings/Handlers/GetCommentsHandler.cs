using Reelix.Api.Authentication;
using Reelix.Api.Ratings.Contracts;
using Reelix.Application.Ratings;

namespace Reelix.Api.Ratings.Handlers;

/// <summary>Handler of <c>GET /api/v1/comments/{targetType}/{targetId}</c>.</summary>
internal static class GetCommentsHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetCommentsUseCase useCase,
        string targetType,
        Guid targetId,
        Guid? seriesId,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        if (!RatingTargetTypes.TryParse(targetType, out var type))
        {
            return RatingTargetTypes.Invalid();
        }

        var result = await useCase.ExecuteAsync(
            new GetCommentsQuery(subjectId, targetId, type, seriesId, page, pageSize),
            cancellationToken);
        return Results.Ok(PagedCommentsResponse.From(result.Comments));
    }
}
