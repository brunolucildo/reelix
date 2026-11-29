using Reelix.Api.Authentication;
using Reelix.Api.Social.Contracts;
using Reelix.Application.Social;

namespace Reelix.Api.Social.Handlers;

/// <summary>Handler of <c>GET /api/v1/social/feed</c>.</summary>
internal static class GetSocialFeedHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetSocialFeedUseCase useCase,
        string? cursor,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new GetSocialFeedQuery(subjectId, cursor), cancellationToken);
        return Results.Ok(SocialActivityPageResponse.From(result.Feed));
    }
}
