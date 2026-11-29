using Reelix.Api.Catalog.Contracts;
using Reelix.Api.Catalog.Handlers;
using Reelix.Api.Errors;

namespace Reelix.Api.Catalog;

public static class CatalogEndpoints
{
    private const string InvalidRequestTitle = "Solicitação de catálogo inválida.";

    public static RouteGroupBuilder MapCatalogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/catalog")
            .WithTags("Catalog")
            .RequireAuthorization();
        var problems = new ApplicationProblemOptions { ValidationTitle = InvalidRequestTitle };

        group.MapGet("/genres", GetCatalogGenresHandler.HandleAsync)
            .WithName("GetCatalogGenres")
            .WithSummary("Get official movie or series genres.")
            .WithApplicationProblems(problems with { Dependency = DependencyProblemStyle.TypeOnly })
            .Produces<IReadOnlyList<CatalogGenreResponse>>()
            .ProducesProviderProblems();

        group.MapGet("/search", SearchCatalogHandler.HandleAsync)
            .WithName("SearchCatalog")
            .WithSummary("Search movies and series in a catalog provider.")
            .WithDescription("Use provider 'tmdb' or 'omdb'. Omit type to search movies and series.")
            .WithApplicationProblems(problems)
            .Produces<CatalogSearchPageResponse>()
            .ProducesProviderProblems();

        group.MapGet("/discover", DiscoverCatalogHandler.HandleAsync)
            .WithName("DiscoverCatalog")
            .WithSummary("Discover popular or upcoming movies and series.")
            .WithApplicationProblems(problems)
            .Produces<CatalogDiscoveryPageResponse>()
            .ProducesProviderProblems();

        group.MapGet("/{provider}/{contentType}/{externalId}", GetCatalogTitleHandler.HandleAsync)
            .WithName("GetCatalogTitle")
            .WithSummary("Get normalized details for a movie or series.")
            .WithDescription("Use contentType 'movie' or 'series'. External IDs are provider-specific.")
            .WithApplicationProblems(problems)
            .Produces<CatalogTitleResponse>()
            .ProducesProviderProblems(withNotFound: true);

        group.MapGet("/{provider}/series/{externalSeriesId}/seasons/{seasonNumber:int}", GetCatalogSeasonHandler.HandleAsync)
            .WithName("GetCatalogSeason")
            .WithSummary("Get a series season and its available episodes.")
            .WithApplicationProblems(problems)
            .Produces<CatalogSeasonResponse>()
            .ProducesProviderProblems(withNotFound: true);

        group.MapGet("/{provider}/series/{externalSeriesId}/seasons", GetCatalogSeasonsHandler.HandleAsync)
            .WithName("GetCatalogSeasons")
            .WithSummary("Get the available seasons for a series.")
            .WithApplicationProblems(problems)
            .Produces<IReadOnlyList<CatalogSeasonSummaryResponse>>()
            .ProducesProviderProblems(withNotFound: true);

        return group;
    }

    private static RouteHandlerBuilder ProducesProviderProblems(
        this RouteHandlerBuilder builder,
        bool withNotFound = false)
    {
        builder.ProducesProblem(StatusCodes.Status400BadRequest);
        if (withNotFound)
        {
            builder.ProducesProblem(StatusCodes.Status404NotFound);
        }

        return builder
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);
    }
}
