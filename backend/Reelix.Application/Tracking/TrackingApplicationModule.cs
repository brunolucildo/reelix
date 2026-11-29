using Microsoft.Extensions.DependencyInjection;

namespace Reelix.Application.Tracking;

public static class TrackingApplicationModule
{
    public static IServiceCollection AddTrackingApplication(this IServiceCollection services)
    {
        services.AddScoped<TrackedContent>();
        services.AddScoped<GetWatchHistoryUseCase>();
        services.AddScoped<MarkMovieWatchedUseCase>();
        services.AddScoped<GetMovieTrackingStatusUseCase>();
        services.AddScoped<RemoveWatchedMovieUseCase>();
        services.AddScoped<MarkEpisodeWatchedUseCase>();
        services.AddScoped<RemoveWatchedEpisodeUseCase>();
        services.AddScoped<GetTrackedSeriesUseCase>();
        services.AddScoped<GetSeriesProgressUseCase>();
        services.AddScoped<GetSeasonProgressUseCase>();
        services.AddScoped<GetPendingEpisodesUseCase>();
        return services;
    }
}
