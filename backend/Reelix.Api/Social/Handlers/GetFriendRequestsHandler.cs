using Reelix.Api.Authentication;
using Reelix.Api.Social.Contracts;
using Reelix.Application.Social;

namespace Reelix.Api.Social.Handlers;

/// <summary>Handler of <c>GET /api/v1/social/friend-requests</c>; <c>direction</c> is <c>incoming</c> (default) or <c>outgoing</c>.</summary>
internal static class GetFriendRequestsHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetFriendRequestsUseCase useCase,
        string? direction,
        string? cursor,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        if (direction is not (null or "incoming" or "outgoing"))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Direção inválida.",
                detail: "Use incoming ou outgoing.");
        }

        var result = await useCase.ExecuteAsync(
            new GetFriendRequestsQuery(subjectId, direction != "outgoing", cursor),
            cancellationToken);
        return Results.Ok(new SocialPageResponse<FriendRequestResponse>(
            result.Requests.Items.Select(FriendRequestResponse.From).ToArray(),
            result.Requests.NextCursor));
    }
}
