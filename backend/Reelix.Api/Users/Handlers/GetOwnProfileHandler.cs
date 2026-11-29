using Reelix.Api.Authentication;
using Reelix.Api.Users.Contracts;
using Reelix.Application.Users;

namespace Reelix.Api.Users.Handlers;

/// <summary>Handler of <c>GET /api/v1/profile</c>.</summary>
internal static class GetOwnProfileHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetOwnProfileUseCase useCase,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new GetOwnProfileQuery(subjectId), cancellationToken);
        return Results.Ok(UserProfileResponse.From(result.Profile));
    }
}
