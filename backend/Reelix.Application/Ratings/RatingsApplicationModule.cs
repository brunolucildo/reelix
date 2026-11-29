using Microsoft.Extensions.DependencyInjection;

namespace Reelix.Application.Ratings;

public static class RatingsApplicationModule
{
    public static IServiceCollection AddRatingsApplication(this IServiceCollection services)
    {
        services.AddScoped<ReviewTargets>();
        services.AddScoped<GetOwnRatingsUseCase>();
        services.AddScoped<GetRatingSummaryUseCase>();
        services.AddScoped<UpsertRatingUseCase>();
        services.AddScoped<DeleteRatingUseCase>();
        services.AddScoped<GetCommentsUseCase>();
        services.AddScoped<CreateCommentUseCase>();
        services.AddScoped<UpdateCommentUseCase>();
        services.AddScoped<DeleteCommentUseCase>();
        services.AddScoped<RevealCommentUseCase>();
        services.AddScoped<ProcessCommentModerationUseCase>();
        return services;
    }
}
