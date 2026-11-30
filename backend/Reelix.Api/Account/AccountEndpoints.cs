using Reelix.Api.Account.Handlers;
using Reelix.Api.Errors;

namespace Reelix.Api.Account;

/// <summary>The account lifecycle routes (spec 0027). They are the only routes a deactivated account may still call.</summary>
public static class AccountEndpoints
{
    public const string PathPrefix = "/api/v1/account";

    public static RouteGroupBuilder MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(PathPrefix)
            .WithTags("Account")
            .RequireAuthorization()
            .WithApplicationProblems();

        group.MapGet("/export", ExportAccountDataHandler.HandleAsync)
            .WithName("ExportAccountData")
            .RequireRateLimiting("account-export");

        group.MapPost("/deletion", RequestAccountDeletionHandler.HandleAsync)
            .WithName("RequestAccountDeletion")
            .RequireRateLimiting("account-write");

        group.MapPost("/deletion/cancel", CancelAccountDeletionHandler.HandleAsync)
            .WithName("CancelAccountDeletion")
            .RequireRateLimiting("account-write");

        return group;
    }
}
