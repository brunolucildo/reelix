using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Reelix.Infrastructure.Persistence;

/// <summary>
/// Readiness probe for the PostgreSQL database (spec 0028, R3): healthy only when a connection opens
/// within the timeout. The result never carries the host, the exception or the connection string.
/// </summary>
public sealed class DatabaseHealthCheck(ReelixDbContext dbContext) : IHealthCheck
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        try
        {
            return await dbContext.Database.CanConnectAsync(timeout.Token)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("database unavailable");
        }
        catch (Exception)
        {
            return HealthCheckResult.Unhealthy("database unavailable");
        }
    }
}
