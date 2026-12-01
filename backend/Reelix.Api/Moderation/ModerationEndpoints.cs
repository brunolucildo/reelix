using Reelix.Api.Errors;
using Reelix.Api.Moderation.Contracts;
using Reelix.Api.Moderation.Handlers;

namespace Reelix.Api.Moderation;

/// <summary>Routes of reports and blocks for the app (spec 0030).</summary>
public static class ModerationEndpoints
{
    public static RouteGroupBuilder MapModerationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var problems = new ApplicationProblemOptions { ValidationTitle = "Denúncia inválida." };
        var group = endpoints.MapGroup("/api/v1")
            .WithTags("Moderation")
            .RequireAuthorization();

        group.MapPost("/reports", ReportContentHandler.HandleAsync)
            .WithName("ReportContent")
            .RequireRateLimiting("reports-write")
            .WithApplicationProblems(problems)
            .Produces<ReportCreatedResponse>(StatusCodes.Status201Created)
            .Produces<ReportCreatedResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapGet("/blocks", GetBlockedPeopleHandler.HandleAsync)
            .WithName("GetBlockedPeople")
            .WithApplicationProblems()
            .Produces<BlockedPeoplePageResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapPut("/blocks/{accountId:guid}", BlockPersonHandler.HandleAsync)
            .WithName("BlockPerson")
            .RequireRateLimiting("blocks-write")
            .WithApplicationProblems()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapDelete("/blocks/{accountId:guid}", UnblockPersonHandler.HandleAsync)
            .WithName("UnblockPerson")
            .RequireRateLimiting("blocks-write")
            .WithApplicationProblems()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        return group;
    }

    /// <summary>
    /// The administrative routes of the owner (spec 0030, R11): no user session, only the key; one rate
    /// limit shared by every caller (the address is not trustworthy behind the proxy) and left out of the
    /// OpenAPI document. They exist only when <c>Admin:ApiKey</c> is configured.
    /// </summary>
    public static RouteGroupBuilder? MapAdminModerationEndpoints(this IEndpointRouteBuilder endpoints, IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration[AdminApiKeyFilter.SettingName]))
        {
            return null;
        }

        var problems = new ApplicationProblemOptions { ValidationTitle = "Solicitação inválida." };
        var group = endpoints.MapGroup("/api/v1/admin/reports")
            .AllowAnonymous()
            .RequireRateLimiting("admin")
            .AddEndpointFilter<AdminApiKeyFilter>()
            .WithApplicationProblems(problems)
            .ExcludeFromDescription();

        group.MapGet("", ListAdminReportsHandler.HandleAsync).WithName("ListAdminReports");
        group.MapGet("/{id:guid}", GetAdminReportHandler.HandleAsync).WithName("GetAdminReport");
        group.MapPost("/{id:guid}/resolve", ResolveAdminReportHandler.HandleAsync).WithName("ResolveAdminReport");
        return group;
    }
}
