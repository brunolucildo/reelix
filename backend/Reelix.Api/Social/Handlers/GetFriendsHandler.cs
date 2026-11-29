using Reelix.Api.Authentication;
using Reelix.Api.Social.Contracts;
using Reelix.Application.Social;

namespace Reelix.Api.Social.Handlers;

/// <summary>Handler of <c>GET /api/v1/social/friends</c>.</summary>
internal static class GetFriendsHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetFriendsUseCase useCase,
        string? cursor,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new GetFriendsQuery(subjectId, cursor), cancellationToken);
        return Results.Ok(new SocialPageResponse<FriendItemResponse>(
            result.Friends.Items.Select(FriendItemResponse.From).ToArray(),
            result.Friends.NextCursor));
    }
}
