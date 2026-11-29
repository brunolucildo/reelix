using Reelix.Api.Authentication;
using Reelix.Api.Social.Contracts;
using Reelix.Application.Social;

namespace Reelix.Api.Social.Handlers;

/// <summary>Handler of <c>POST /api/v1/social/friend-requests</c>.</summary>
internal static class SendFriendRequestHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        SendFriendRequestUseCase useCase,
        CreateFriendRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new SendFriendRequestCommand(subjectId, request.AccountId), cancellationToken);
        return result.Request is null
            ? Results.NotFound()
            : Results.Created("/api/v1/social/friend-requests", SocialActionResult.From(result.Request));
    }
}
