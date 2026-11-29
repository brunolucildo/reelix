using Reelix.Api.Authentication;
using Reelix.Api.Social.Contracts;
using Reelix.Application.Social;

namespace Reelix.Api.Social.Handlers;

/// <summary>Handler of <c>GET /api/v1/social/users</c>.</summary>
internal static class SearchSocialUsersHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        SearchSocialUsersUseCase useCase,
        string query,
        int? limit,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new SearchSocialUsersQuery(subjectId, query, limit ?? 20), cancellationToken);
        return Results.Ok(result.Users.Select(SocialUserResponse.From).ToArray());
    }
}
