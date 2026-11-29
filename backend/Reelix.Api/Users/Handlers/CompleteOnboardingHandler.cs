using Reelix.Api.Authentication;
using Reelix.Api.Users.Contracts;
using Reelix.Application.Users;

namespace Reelix.Api.Users.Handlers;

/// <summary>Handler of <c>POST /api/v1/onboarding/complete</c>.</summary>
internal static class CompleteOnboardingHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        CompleteOnboardingUseCase useCase,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new CompleteOnboardingCommand(subjectId), cancellationToken);
        return Results.Ok(OnboardingPreferencesResponse.From(result.Preferences));
    }
}
