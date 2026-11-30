using Microsoft.Extensions.DependencyInjection;
using Reelix.Application.Authentication;
using Reelix.Application.Moderation;
using Reelix.Infrastructure.Persistence.Moderation;

namespace Reelix.Infrastructure;

public static class ModerationInfrastructureModule
{
    public static IServiceCollection AddModerationInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<BlockStore>();
        services.AddScoped<IBlockStore>(provider => provider.GetRequiredService<BlockStore>());
        services.AddScoped<IBlockDirectory>(provider => provider.GetRequiredService<BlockStore>());
        services.AddScoped<IAccountDataContributor, ModerationAccountData>();
        return services;
    }
}
