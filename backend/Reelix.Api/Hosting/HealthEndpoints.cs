using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Reelix.Infrastructure.Persistence;

namespace Reelix.Api.Hosting;

/// <summary>
/// <c>/health/live</c> (process only) and <c>/health/ready</c> (database), public and without
/// details (spec 0028, R3). No rate limit policy applies to them.
/// </summary>
public static class HealthEndpoints
{
    public static IServiceCollection AddReelixHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);
        return services;
    }

    /// <summary>
    /// Adds <c>X-Reelix-Version</c> (the <c>APP_VERSION</c> setting, the deployed commit) to the health
    /// responses, so the deploy smoke test can tell the new version from the one it replaces (spec 0028, R13).
    /// </summary>
    public static IApplicationBuilder UseReelixVersionHeader(this IApplicationBuilder app, IConfiguration configuration)
    {
        var version = configuration["APP_VERSION"];
        if (string.IsNullOrWhiteSpace(version))
        {
            return app;
        }

        return app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/health"))
            {
                context.Response.Headers["X-Reelix-Version"] = version;
            }

            await next();
        });
    }

    public static IEndpointRouteBuilder MapReelixHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
            .ExcludeFromDescription();
        endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains("ready"),
            ResponseWriter = static (context, _) =>
            {
                context.Response.ContentType = "text/plain";
                return context.Response.WriteAsync(
                    context.Response.StatusCode == StatusCodes.Status200OK ? "Healthy" : "Unhealthy");
            },
        }).ExcludeFromDescription();
        return endpoints;
    }
}
