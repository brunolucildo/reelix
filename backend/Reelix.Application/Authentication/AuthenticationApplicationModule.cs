using Microsoft.Extensions.DependencyInjection;

namespace Reelix.Application.Authentication;

public static class AuthenticationApplicationModule
{
    public static IServiceCollection AddAuthenticationApplication(this IServiceCollection services)
    {
        services.AddScoped<GetAuthenticatedAccountUseCase>();
        services.AddScoped<GetAccountStatusUseCase>();
        services.AddScoped<ExportAccountDataUseCase>();
        services.AddScoped<RequestAccountDeletionUseCase>();
        services.AddScoped<CancelAccountDeletionUseCase>();
        services.AddScoped<PurgeDeletedAccountsUseCase>();
        return services;
    }
}
