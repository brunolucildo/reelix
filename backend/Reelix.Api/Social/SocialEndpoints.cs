using Reelix.Api.Errors;
using Reelix.Api.Social.Contracts;
using Reelix.Api.Social.Handlers;

namespace Reelix.Api.Social;

/// <summary>Routes of Social. Each route words its 400 and 409 titles as before the refactoring.</summary>
public static class SocialEndpoints
{
    private static readonly ApplicationProblemOptions Search = new() { ValidationTitle = "Busca inválida." };
    private static readonly ApplicationProblemOptions Send = new() { ConflictTitle = "A solicitação não pode ser enviada." };
    private static readonly ApplicationProblemOptions Answer = new() { ConflictTitle = "A solicitação não pode ser respondida." };
    private static readonly ApplicationProblemOptions Cancel = new() { ConflictTitle = "A solicitação não pode ser cancelada." };
    private static readonly ApplicationProblemOptions Remove = new() { ConflictTitle = "A amizade não pode ser removida." };
    private static readonly ApplicationProblemOptions Paging = new() { ValidationTitle = "Paginação inválida." };
    private static readonly ApplicationProblemOptions Cursor = new() { ValidationTitle = "Cursor inválido." };

    public static RouteGroupBuilder MapSocialEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/social")
            .WithTags("Social")
            .RequireAuthorization();

        group.MapGet("/users", SearchSocialUsersHandler.HandleAsync)
            .WithName("SearchSocialUsers")
            .RequireRateLimiting("social-search")
            .WithApplicationProblems(Search)
            .Produces<IReadOnlyList<SocialUserResponse>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapPost("/friend-requests", SendFriendRequestHandler.HandleAsync)
            .WithName("SendFriendRequest")
            .RequireRateLimiting("social-write")
            .WithApplicationProblems(Send)
            .Produces<SocialActionResult>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapGet("/friend-requests", GetFriendRequestsHandler.HandleAsync)
            .WithName("GetFriendRequests")
            .WithApplicationProblems(Paging)
            .Produces<SocialPageResponse<FriendRequestResponse>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapPut("/friend-requests/{relationshipId:guid}/accept", AcceptFriendRequestHandler.HandleAsync)
            .WithName("AcceptFriendRequest")
            .RequireRateLimiting("social-write")
            .WithApplicationProblems(Answer);
        group.MapPut("/friend-requests/{relationshipId:guid}/decline", DeclineFriendRequestHandler.HandleAsync)
            .WithName("DeclineFriendRequest")
            .RequireRateLimiting("social-write")
            .WithApplicationProblems(Answer);
        group.MapDelete("/friend-requests/{relationshipId:guid}", CancelFriendRequestHandler.HandleAsync)
            .WithName("CancelFriendRequest")
            .RequireRateLimiting("social-write")
            .WithApplicationProblems(Cancel);
        group.MapGet("/friends", GetFriendsHandler.HandleAsync)
            .WithName("GetFriends")
            .WithApplicationProblems(Paging)
            .Produces<SocialPageResponse<FriendItemResponse>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapGet("/friends/{accountId:guid}/profile", GetFriendProfileHandler.HandleAsync)
            .WithName("GetFriendProfile")
            .Produces<FriendProfileResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/friends/{relationshipId:guid}", RemoveFriendHandler.HandleAsync)
            .WithName("RemoveFriend")
            .RequireRateLimiting("social-write")
            .WithApplicationProblems(Remove);
        group.MapGet("/friends/{accountId:guid}/activities", GetFriendActivitiesHandler.HandleAsync)
            .WithName("GetFriendActivities")
            .WithApplicationProblems(Cursor)
            .Produces<SocialActivityPageResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapGet("/feed", GetSocialFeedHandler.HandleAsync)
            .WithName("GetSocialFeed")
            .WithApplicationProblems(Cursor)
            .Produces<SocialActivityPageResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return group;
    }
}
