using Microsoft.Extensions.DependencyInjection;
using Reelix.Application.Authentication;
using Reelix.Application.Social;
using Reelix.Infrastructure.Persistence.Social;

namespace Reelix.Infrastructure;

public static class SocialInfrastructureModule
{
    public static IServiceCollection AddSocialInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<FriendRelationshipStore>();
        services.AddScoped<IFriendRelationshipStore>(provider => provider.GetRequiredService<FriendRelationshipStore>());
        services.AddScoped<IFriendRelationshipReader>(provider => provider.GetRequiredService<FriendRelationshipStore>());
        services.AddScoped<FriendDirectory>();
        services.AddScoped<IFriendDirectory>(provider => provider.GetRequiredService<FriendDirectory>());
        services.AddScoped<Reelix.Application.Notifications.IFriendships>(provider =>
            provider.GetRequiredService<FriendDirectory>());
        services.AddScoped<IAccountDataContributor, SocialAccountData>();
        services.AddScoped<IFriendshipTerminator, FriendshipTerminator>();
        return services;
    }
}
