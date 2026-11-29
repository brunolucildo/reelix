using Reelix.Api.Errors;
using Reelix.Api.Users.Contracts;
using Reelix.Api.Users.Handlers;

namespace Reelix.Api.Users;

/// <summary>Routes of the onboarding. A provider failure of the genre check shows only its message and type.</summary>
public static class OnboardingEndpoints
{
    private static readonly ApplicationProblemOptions Problems = new()
    {
        ValidationTitle = "Preferências de onboarding inválidas.",
        Dependency = DependencyProblemStyle.TypeOnly,
    };

    public static RouteGroupBuilder MapOnboardingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/onboarding")
            .WithTags("Onboarding")
            .RequireAuthorization();

        group.MapGet("", GetOnboardingHandler.HandleAsync)
            .WithName("GetOnboardingPreferences")
            .Produces<OnboardingPreferencesResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapPut("/progress", SaveOnboardingProgressHandler.HandleAsync)
            .WithName("SaveOnboardingProgress")
            .WithApplicationProblems(Problems)
            .Produces<OnboardingPreferencesResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        group.MapPost("/complete", CompleteOnboardingHandler.HandleAsync)
            .WithName("CompleteOnboarding")
            .Produces<OnboardingPreferencesResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return group;
    }
}
