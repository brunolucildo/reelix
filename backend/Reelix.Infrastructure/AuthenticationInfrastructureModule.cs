using Microsoft.Extensions.DependencyInjection;
using Reelix.Application.Authentication;
using Reelix.Infrastructure.Persistence.Authentication;

namespace Reelix.Infrastructure;

public static class AuthenticationInfrastructureModule
{
    public static IServiceCollection AddAuthenticationInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IUserAccountRepository, UserAccountRepository>();
        services.AddScoped<IAccountLock, AccountLock>();
        return services;
    }
}
