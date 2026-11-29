using Reelix.Api.Errors;
using Reelix.Api.Ratings.Contracts;
using Reelix.Api.Ratings.Handlers;

namespace Reelix.Api.Ratings;

/// <summary>
/// Routes of Ratings and Comments. Errors go through the shared mapper; the delete and reveal
/// routes keep no mapping (an empty id there is still answered by the host as 500, as before the
/// refactoring), so their contract does not change.
/// </summary>
public static class RatingsCommentsEndpoints
{
    private static readonly ApplicationProblemOptions Problems = new()
    {
        ValidationTitle = "Solicitação inválida.",
        NotFoundTitle = "Conteúdo não encontrado.",
    };

    public static RouteGroupBuilder MapRatingsCommentsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1")
            .WithTags("Ratings and comments")
            .RequireAuthorization();

        group.MapGet("/ratings/mine", GetOwnRatingsHandler.HandleAsync)
            .WithName("GetOwnRatings")
            .WithSummary("Get the authenticated account's ratings, including private ratings, with pagination.")
            .WithApplicationProblems(Problems)
            .Produces<OwnRatingsPageResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapGet("/ratings/{targetType}/{targetId:guid}", GetRatingSummaryHandler.HandleAsync)
            .WithName("GetRatingSummary")
            .WithSummary("Get public rating statistics and the caller's own rating.")
            .WithApplicationProblems(Problems)
            .Produces<RatingSummaryResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPut("/ratings/{targetType}/{targetId:guid}", UpsertRatingHandler.HandleAsync)
            .WithName("UpsertRating")
            .WithSummary("Create or update the authenticated user's rating.")
            .RequireRateLimiting("reviews-write")
            .WithApplicationProblems(Problems)
            .Produces<RatingSummaryResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapDelete("/ratings/{targetType}/{targetId:guid}", DeleteRatingHandler.HandleAsync)
            .WithName("DeleteRating")
            .WithSummary("Delete the authenticated user's rating.")
            .RequireRateLimiting("reviews-write")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapGet("/comments/{targetType}/{targetId:guid}", GetCommentsHandler.HandleAsync)
            .WithName("GetComments")
            .WithSummary("Get public comments and the caller's own comments for a catalog target.")
            .WithApplicationProblems(Problems)
            .Produces<PagedCommentsResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("/comments/{targetType}/{targetId:guid}", CreateCommentHandler.HandleAsync)
            .WithName("CreateComment")
            .WithSummary("Create a comment for a catalog target.")
            .RequireRateLimiting("reviews-write")
            .WithApplicationProblems(Problems)
            .Produces<CommentResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapPut("/comments/{commentId:guid}", UpdateCommentHandler.HandleAsync)
            .WithName("UpdateComment")
            .WithSummary("Update one of the authenticated user's comments.")
            .RequireRateLimiting("reviews-write")
            .WithApplicationProblems(Problems)
            .Produces<CommentResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapDelete("/comments/{commentId:guid}", DeleteCommentHandler.HandleAsync)
            .WithName("DeleteComment")
            .WithSummary("Delete one of the authenticated user's comments.")
            .RequireRateLimiting("reviews-write")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapPost("/comments/{commentId:guid}/reveal", RevealCommentHandler.HandleAsync)
            .WithName("RevealComment")
            .WithSummary("Reveal a published comment after rechecking its audience.")
            .Produces<RevealedCommentResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }
}
