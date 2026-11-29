using Microsoft.Extensions.DependencyInjection;

namespace Reelix.Application.Social;

public static class SocialApplicationModule
{
    public static IServiceCollection AddSocialApplication(this IServiceCollection services)
    {
        services.AddScoped<SocialTimeline>();
        services.AddScoped<SearchSocialUsersUseCase>();
        services.AddScoped<SendFriendRequestUseCase>();
        services.AddScoped<GetFriendRequestsUseCase>();
        services.AddScoped<AcceptFriendRequestUseCase>();
        services.AddScoped<DeclineFriendRequestUseCase>();
        services.AddScoped<CancelFriendRequestUseCase>();
        services.AddScoped<GetFriendsUseCase>();
        services.AddScoped<GetFriendProfileUseCase>();
        services.AddScoped<RemoveFriendUseCase>();
        services.AddScoped<GetFriendActivitiesUseCase>();
        services.AddScoped<GetSocialFeedUseCase>();
        return services;
    }
}
