using Reelix.Api.Authentication;
using Reelix.Api.Lists.Contracts;
using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Handlers;

/// <summary>Handler of <c>POST /api/v1/title-status</c>.</summary>
internal static class GetTitleRelationStatusesHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetTitleRelationStatusesUseCase useCase,
        TitleStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new GetTitleRelationStatusesQuery(subjectId, request.TitleIds),
            cancellationToken);
        return Results.Ok(TitleRelationStatusResponse.From(result.Statuses));
    }
}
