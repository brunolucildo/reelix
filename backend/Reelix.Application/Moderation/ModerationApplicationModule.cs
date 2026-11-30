using Microsoft.Extensions.DependencyInjection;

namespace Reelix.Application.Moderation;

public static class ModerationApplicationModule
{
    public static IServiceCollection AddModerationApplication(this IServiceCollection services)
    {
        services.AddScoped<ReportContentUseCase>();
        services.AddScoped<BlockPersonUseCase>();
        services.AddScoped<UnblockPersonUseCase>();
        services.AddScoped<GetBlockedPeopleUseCase>();
        services.AddScoped<ListReportsUseCase>();
        services.AddScoped<GetReportUseCase>();
        services.AddScoped<ResolveReportUseCase>();
        services.AddScoped<PurgeExpiredReportsUseCase>();
        return services;
    }
}
