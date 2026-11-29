using Reelix.Api.Errors;
using Reelix.Api.Lists.Contracts;
using Reelix.Api.Lists.Handlers;

namespace Reelix.Api.Lists;

public static class ListsEndpoints
{
    private static readonly ApplicationProblemOptions Problems = new() { ValidationTitle = "Dados da lista inválidos." };

    public static RouteGroupBuilder MapListsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1")
            .WithTags("Favorites and Lists")
            .RequireAuthorization();

        group.MapGet("/favorites", GetFavoritesHandler.HandleAsync)
            .WithName("GetFavorites")
            .WithSummary("Get the authenticated user's favorites.")
            .WithApplicationProblems(Problems)
            .Produces<PagedTitleListResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized);
        group.MapPost("/title-status", GetTitleRelationStatusesHandler.HandleAsync)
            .WithName("GetTitleRelationStatuses")
            .WithSummary("Get favorite and watchlist state for catalog titles.")
            .WithApplicationProblems(Problems)
            .Produces<IReadOnlyList<TitleRelationStatusResponse>>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized);
        group.MapPut("/favorites/{titleId:guid}", AddFavoriteHandler.HandleAsync)
            .WithName("AddFavorite")
            .WithSummary("Add a catalog title to favorites.")
            .WithApplicationProblems(Problems)
            .Produces<MutationResult>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status404NotFound);
        group.MapDelete("/favorites/{titleId:guid}", RemoveFavoriteHandler.HandleAsync)
            .WithName("RemoveFavorite")
            .WithSummary("Remove a title from favorites.")
            .WithApplicationProblems(Problems)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status401Unauthorized);

        group.MapGet("/watchlist", GetWatchlistHandler.HandleAsync)
            .WithName("GetWatchlist")
            .WithSummary("Get the authenticated user's watchlist.")
            .WithApplicationProblems(Problems)
            .Produces<PagedTitleListResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized);
        group.MapPut("/watchlist/{titleId:guid}", AddWatchlistTitleHandler.HandleAsync)
            .WithName("AddWatchlistTitle")
            .WithSummary("Add a catalog title to the watchlist.")
            .WithApplicationProblems(Problems)
            .Produces<MutationResult>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status404NotFound);
        group.MapDelete("/watchlist/{titleId:guid}", RemoveWatchlistTitleHandler.HandleAsync)
            .WithName("RemoveWatchlistTitle")
            .WithSummary("Remove a title from the watchlist.")
            .WithApplicationProblems(Problems)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status401Unauthorized);

        group.MapGet("/lists", GetCustomListsHandler.HandleAsync)
            .WithName("GetCustomLists")
            .WithSummary("Get the authenticated user's private lists.")
            .WithApplicationProblems(Problems)
            .Produces<PagedCustomListsResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized);
        group.MapPost("/lists", CreateCustomListHandler.HandleAsync)
            .WithName("CreateCustomList")
            .WithSummary("Create a private custom list.")
            .WithApplicationProblems(Problems)
            .Produces<CustomListSummaryResponse>(StatusCodes.Status201Created)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized);
        group.MapGet("/lists/{listId:guid}", GetCustomListHandler.HandleAsync)
            .WithName("GetCustomList")
            .WithSummary("Get one of the authenticated user's private lists.")
            .WithApplicationProblems(Problems)
            .Produces<CustomListDataResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status404NotFound);
        group.MapPut("/lists/{listId:guid}", UpdateCustomListHandler.HandleAsync)
            .WithName("UpdateCustomList")
            .WithSummary("Update one of the authenticated user's private lists.")
            .WithApplicationProblems(Problems)
            .Produces<CustomListSummaryResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status404NotFound);
        group.MapDelete("/lists/{listId:guid}", DeleteCustomListHandler.HandleAsync)
            .WithName("DeleteCustomList")
            .WithSummary("Delete one of the authenticated user's private lists.")
            .WithApplicationProblems(Problems)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status401Unauthorized);
        group.MapPut("/lists/{listId:guid}/titles/{titleId:guid}", AddCustomListTitleHandler.HandleAsync)
            .WithName("AddCustomListTitle")
            .WithSummary("Add a catalog title to a private list.")
            .WithApplicationProblems(Problems)
            .Produces<MutationResult>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status404NotFound);
        group.MapDelete("/lists/{listId:guid}/titles/{titleId:guid}", RemoveCustomListTitleHandler.HandleAsync)
            .WithName("RemoveCustomListTitle")
            .WithSummary("Remove a title from a private list.")
            .WithApplicationProblems(Problems)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status404NotFound);
        group.MapPut("/lists/{listId:guid}/titles/order", ReorderCustomListTitlesHandler.HandleAsync)
            .WithName("ReorderCustomListTitles")
            .WithSummary("Set the order of every title in a private list.")
            .WithApplicationProblems(Problems)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest,
                StatusCodes.Status401Unauthorized,
                StatusCodes.Status409Conflict,
                StatusCodes.Status404NotFound);

        return group;
    }

    private static RouteHandlerBuilder ProducesProblems(this RouteHandlerBuilder builder, params int[] statusCodes)
    {
        foreach (var statusCode in statusCodes)
        {
            builder.ProducesProblem(statusCode);
        }

        return builder;
    }
}
