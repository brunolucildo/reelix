using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reelix.Application.Authentication;
using Reelix.Infrastructure.Authentication;
using Reelix.Infrastructure.Persistence.Authentication;

namespace Reelix.Infrastructure;

public static class AuthenticationInfrastructureModule
{
    public static IServiceCollection AddAuthenticationInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<IUserAccountRepository, UserAccountRepository>();
        services.AddScoped<IAccountLock, AccountLock>();
        services.AddScoped<IInactiveAccountDirectory, InactiveAccountDirectory>();
        services.AddScoped<IAccountErasureTransaction, AccountErasureTransaction>();
        services.AddOptions<SupabaseAdminOptions>().Bind(configuration.GetSection(SupabaseAdminOptions.SectionName));
        services.AddHttpClient<IIdentityAccountRemover, SupabaseIdentityAccountRemover>((serviceProvider, client) =>
        {
            var url = configuration[$"{SupabaseAdminOptions.SectionName}:Url"]?.Trim().TrimEnd('/');
            if (!string.IsNullOrEmpty(url))
            {
                client.BaseAddress = new Uri(url + "/");
            }

            client.Timeout = TimeSpan.FromSeconds(15);
        });
        return services;
    }
}
