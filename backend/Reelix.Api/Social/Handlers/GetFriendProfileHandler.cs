using Reelix.Api.Authentication;
using Reelix.Api.Social.Contracts;
using Reelix.Application.Social;

namespace Reelix.Api.Social.Handlers;

/// <summary>Handler of <c>GET /api/v1/social/friends/{accountId}/profile</c>.</summary>
internal static class GetFriendProfileHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetFriendProfileUseCase useCase,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new GetFriendProfileQuery(subjectId, accountId), cancellationToken);
        return result.Profile is null ? Results.NotFound() : Results.Ok(FriendProfileResponse.From(result.Profile));
    }
}
