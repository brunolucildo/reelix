using Microsoft.Extensions.DependencyInjection;

namespace Reelix.Application.Users;

public static class UsersApplicationModule
{
    public static IServiceCollection AddUsersApplication(this IServiceCollection services)
    {
        services.AddScoped<OnboardingRules>();
        services.AddScoped<GetOnboardingUseCase>();
        services.AddScoped<SaveOnboardingProgressUseCase>();
        services.AddScoped<CompleteOnboardingUseCase>();
        services.AddScoped<GetOwnProfileUseCase>();
        services.AddScoped<UpdateOwnProfileUseCase>();
        services.AddScoped<GetPublicProfileUseCase>();
        return services;
    }
}
