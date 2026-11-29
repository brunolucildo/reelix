using Reelix.Api.Errors;
using Reelix.Api.Tracking.Contracts;
using Reelix.Api.Tracking.Handlers;

namespace Reelix.Api.Tracking;

public static class TrackingEndpoints
{
    /// <summary>
    /// How Tracking words its errors: a fixed 404 for content missing from the catalog and an
    /// opaque provider failure (no provider message, no <c>code</c>, no <c>Retry-After</c>).
    /// </summary>
    private static readonly ApplicationProblemOptions Problems = new()
    {
        ValidationTitle = "Solicitação de acompanhamento inválida.",
        NotFoundTitle = "Conteúdo não encontrado.",
        NotFoundDetail = "O conteúdo não está disponível no catálogo.",
        Dependency = DependencyProblemStyle.Opaque,
        OpaqueDependencyTitle = "Não foi possível consultar o catálogo.",
        OpaqueDependencyDetail = "Tente novamente mais tarde.",
    };

    public static RouteGroupBuilder MapTrackingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/tracking")
            .WithTags("Tracking")
            .RequireAuthorization();

        group.MapGet("/history", GetWatchHistoryHandler.HandleAsync)
            .WithName("GetWatchHistory")
            .WithSummary("Get the authenticated user's paginated watch history.")
            .WithApplicationProblems(Problems)
            .Produces<TrackingPageResponse<TrackingHistoryEntryResponse>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapPut("/movies/{titleId:guid}", MarkMovieWatchedHandler.HandleAsync)
            .WithName("MarkMovieWatched")
            .WithSummary("Mark a movie as watched or correct its watch date.")
            .WithApplicationProblems(Problems)
            .Produces<TrackingHistoryEntryResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapGet("/movies/{titleId:guid}", GetMovieTrackingStatusHandler.HandleAsync)
            .WithName("GetMovieTrackingStatus")
            .WithSummary("Get whether a movie is in the authenticated user's watch history.")
            .WithApplicationProblems(Problems)
            .Produces<bool>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/movies/{titleId:guid}", RemoveWatchedMovieHandler.HandleAsync)
            .WithName("RemoveWatchedMovie")
            .WithSummary("Remove a movie from the authenticated user's watch history.")
            .WithApplicationProblems(Problems)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapPut("/series/{seriesId:guid}/episodes/{episodeId:guid}", MarkEpisodeWatchedHandler.HandleAsync)
            .WithName("MarkEpisodeWatched")
            .WithSummary("Mark an episode as watched or correct its watch date.")
            .WithApplicationProblems(Problems)
            .Produces<TrackingHistoryEntryResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapDelete("/series/{seriesId:guid}/episodes/{episodeId:guid}", RemoveWatchedEpisodeHandler.HandleAsync)
            .WithName("RemoveWatchedEpisode")
            .WithSummary("Remove an episode from the authenticated user's watch history.")
            .WithApplicationProblems(Problems)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapGet("/series", GetTrackedSeriesHandler.HandleAsync)
            .WithName("GetTrackedSeries")
            .WithSummary("Get series with watched episodes and their watched counts.")
            .WithApplicationProblems(Problems)
            .Produces<TrackingPageResponse<TrackedSeriesResponse>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapGet("/series/{seriesId:guid}/progress", GetSeriesProgressHandler.HandleAsync)
            .WithName("GetSeriesProgress")
            .WithSummary("Get released episode progress across all seasons, including specials.")
            .WithApplicationProblems(Problems)
            .Produces<SeriesProgressResponse>()
            .ProducesCatalogBackedProblems();
        group.MapGet("/series/{seriesId:guid}/seasons/{seasonNumber:int}/progress", GetSeasonProgressHandler.HandleAsync)
            .WithName("GetSeasonProgress")
            .WithSummary("Get catalog-backed progress for one season.")
            .WithApplicationProblems(Problems)
            .Produces<SeasonProgressResponse>()
            .ProducesCatalogBackedProblems();
        group.MapGet("/series/{seriesId:guid}/seasons/{seasonNumber:int}/episodes/pending", GetPendingEpisodesHandler.HandleAsync)
            .WithName("GetPendingEpisodes")
            .WithSummary("Get unwatched available episodes from one catalog season.")
            .WithApplicationProblems(Problems)
            .Produces<IReadOnlyList<PendingEpisodeResponse>>()
            .ProducesCatalogBackedProblems();

        return group;
    }

    private static RouteHandlerBuilder ProducesCatalogBackedProblems(this RouteHandlerBuilder builder) =>
        builder
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);
}
