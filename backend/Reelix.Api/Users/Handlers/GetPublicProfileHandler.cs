using Reelix.Api.Authentication;
using Reelix.Api.Users.Contracts;
using Reelix.Application.Users;

namespace Reelix.Api.Users.Handlers;

/// <summary>Handler of <c>GET /api/v1/profile/{accountId}</c>; any authenticated caller may read a public profile.</summary>
internal static class GetPublicProfileHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetPublicProfileUseCase useCase,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new GetPublicProfileQuery(subjectId, accountId), cancellationToken);
        return result.Profile is null ? Results.NotFound() : Results.Ok(PublicUserProfileResponse.From(result.Profile));
    }
}
