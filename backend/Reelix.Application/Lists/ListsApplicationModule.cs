using Microsoft.Extensions.DependencyInjection;

namespace Reelix.Application.Lists;

public static class ListsApplicationModule
{
    public static IServiceCollection AddListsApplication(this IServiceCollection services)
    {
        services.AddScoped<ListedTitles>();
        services.AddScoped<GetFavoritesUseCase>();
        services.AddScoped<GetTitleRelationStatusesUseCase>();
        services.AddScoped<AddFavoriteUseCase>();
        services.AddScoped<RemoveFavoriteUseCase>();
        services.AddScoped<GetWatchlistUseCase>();
        services.AddScoped<AddWatchlistTitleUseCase>();
        services.AddScoped<RemoveWatchlistTitleUseCase>();
        services.AddScoped<GetCustomListsUseCase>();
        services.AddScoped<CreateCustomListUseCase>();
        services.AddScoped<GetCustomListUseCase>();
        services.AddScoped<UpdateCustomListUseCase>();
        services.AddScoped<DeleteCustomListUseCase>();
        services.AddScoped<AddCustomListTitleUseCase>();
        services.AddScoped<RemoveCustomListTitleUseCase>();
        services.AddScoped<ReorderCustomListTitlesUseCase>();
        return services;
    }
}
