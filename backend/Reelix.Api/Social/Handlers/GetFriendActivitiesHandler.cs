using Reelix.Api.Authentication;
using Reelix.Api.Social.Contracts;
using Reelix.Application.Social;

namespace Reelix.Api.Social.Handlers;

/// <summary>Handler of <c>GET /api/v1/social/friends/{accountId}/activities</c>.</summary>
internal static class GetFriendActivitiesHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetFriendActivitiesUseCase useCase,
        Guid accountId,
        string? cursor,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new GetFriendActivitiesQuery(subjectId, accountId, cursor), cancellationToken);
        return Results.Ok(SocialActivityPageResponse.From(result.Activities));
    }
}
