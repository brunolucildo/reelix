using Microsoft.Extensions.DependencyInjection;
using Reelix.Application.Authentication;
using Reelix.Application.Lists;
using Reelix.Infrastructure.Persistence.Lists;

namespace Reelix.Infrastructure;

public static class ListsInfrastructureModule
{
    public static IServiceCollection AddListsInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IFavoriteTitles, FavoriteTitlesRepository>();
        services.AddScoped<IWatchlistTitles, WatchlistTitlesRepository>();
        services.AddScoped<ITitleRelationStatuses, TitleRelationStatusReader>();
        services.AddScoped<ICustomLists, CustomListsRepository>();
        services.AddScoped<ICustomListTitles, CustomListTitlesRepository>();
        services.AddScoped<ISharedFavoritesReader, SharedFavoritesReader>();
        services.AddScoped<IAccountDataContributor, ListsAccountData>();
        return services;
    }
}
