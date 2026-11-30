using Microsoft.Extensions.DependencyInjection;
using Reelix.Application.Authentication;
using Reelix.Application.Users;
using Reelix.Infrastructure.Persistence.Users;

namespace Reelix.Infrastructure;

public static class UsersInfrastructureModule
{
    public static IServiceCollection AddUsersInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<IUserProfileDirectory, UserProfileDirectory>();
        services.AddScoped<IAccountDataContributor, UsersAccountData>();
        services.AddScoped<UserPreferencesRepository>();
        services.AddScoped<IUserPreferencesRepository>(provider =>
            provider.GetRequiredService<UserPreferencesRepository>());
        services.AddScoped<IUserPreferencesProvisioner>(provider =>
            provider.GetRequiredService<UserPreferencesRepository>());
        return services;
    }
}
