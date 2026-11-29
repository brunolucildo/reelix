using Microsoft.Extensions.DependencyInjection;
using Reelix.Application.Tracking;
using Reelix.Infrastructure.Persistence.Tracking;

namespace Reelix.Infrastructure;

public static class TrackingInfrastructureModule
{
    public static IServiceCollection AddTrackingInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<TrackingRepository>();
        services.AddScoped<ITrackingRecordReader>(provider =>
            provider.GetRequiredService<TrackingRepository>());
        services.AddScoped<ITrackingRecordWriter>(provider =>
            provider.GetRequiredService<TrackingRepository>());
        services.AddScoped<IEpisodeTrackingLookup>(provider =>
            provider.GetRequiredService<TrackingRepository>());
        return services;
    }
}
