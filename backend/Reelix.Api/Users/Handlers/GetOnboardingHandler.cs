using Reelix.Api.Authentication;
using Reelix.Api.Users.Contracts;
using Reelix.Application.Users;

namespace Reelix.Api.Users.Handlers;

/// <summary>Handler of <c>GET /api/v1/onboarding</c>.</summary>
internal static class GetOnboardingHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetOnboardingUseCase useCase,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new GetOnboardingQuery(subjectId), cancellationToken);
        return Results.Ok(OnboardingPreferencesResponse.From(result.Preferences));
    }
}
