using Reelix.Api.Authentication;
using Reelix.Api.Social.Contracts;
using Reelix.Application.Social;

namespace Reelix.Api.Social.Handlers;

/// <summary>Handler of <c>PUT /api/v1/social/friend-requests/{relationshipId}/decline</c>.</summary>
internal static class DeclineFriendRequestHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        DeclineFriendRequestUseCase useCase,
        Guid relationshipId,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new DeclineFriendRequestCommand(subjectId, relationshipId), cancellationToken);
        return result.Relationship is null ? Results.NotFound() : Results.Ok(SocialActionResult.From(result.Relationship));
    }
}
