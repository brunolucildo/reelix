using Microsoft.Extensions.DependencyInjection;

namespace Reelix.Application.Catalog;

public static class CatalogApplicationModule
{
    public static IServiceCollection AddCatalogApplication(this IServiceCollection services)
    {
        services.AddScoped<CatalogProviders>();
        services.AddScoped<CatalogReferenceService>();
        services.AddScoped<CatalogSeasonReader>();
        services.AddScoped<ICatalogSeriesSeasons, CatalogSeriesSeasons>();
        services.AddScoped<ICatalogGenres, CachedCatalogGenres>();
        services.AddScoped<GetCatalogGenresUseCase>();
        services.AddScoped<SearchCatalogUseCase>();
        services.AddScoped<DiscoverCatalogUseCase>();
        services.AddScoped<GetCatalogTitleUseCase>();
        services.AddScoped<GetCatalogSeasonUseCase>();
        services.AddScoped<GetCatalogSeasonsUseCase>();
        return services;
    }
}
