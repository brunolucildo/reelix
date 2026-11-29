using Reelix.Api.Errors;
using Reelix.Api.Users.Contracts;
using Reelix.Api.Users.Handlers;

namespace Reelix.Api.Users;

/// <summary>Routes of the profile.</summary>
public static class ProfileEndpoints
{
    private static readonly ApplicationProblemOptions Problems = new() { ValidationTitle = "Perfil inválido." };

    public static RouteGroupBuilder MapProfileEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/profile")
            .WithTags("Profile")
            .RequireAuthorization();

        group.MapGet("", GetOwnProfileHandler.HandleAsync)
            .WithName("GetOwnProfile")
            .Produces<UserProfileResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapGet("/{accountId:guid}", GetPublicProfileHandler.HandleAsync)
            .WithName("GetPublicProfile")
            .Produces<PublicUserProfileResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPut("", UpdateOwnProfileHandler.HandleAsync)
            .WithName("UpdateOwnProfile")
            .WithApplicationProblems(Problems)
            .Produces<UserProfileResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return group;
    }
}
