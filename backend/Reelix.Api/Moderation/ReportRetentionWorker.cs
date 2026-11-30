using Reelix.Application.Moderation;

namespace Reelix.Api.Moderation;

/// <summary>
/// Runs <see cref="PurgeExpiredReportsUseCase"/> once a day (spec 0030, R15): resolved and dismissed
/// reports are erased twelve months after they were closed. A failed cycle is logged without any
/// report content and retried on the next one; the host never goes down for it.
/// </summary>
public sealed class ReportRetentionWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<ReportRetentionWorker> logger,
    TimeProvider clock) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var useCase = scope.ServiceProvider.GetRequiredService<PurgeExpiredReportsUseCase>();
                var erased = await useCase.ExecuteAsync(stoppingToken);
                if (erased > 0)
                {
                    logger.LogInformation("Report retention erased {Count} closed report(s).", erased);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Report retention cycle failed; it will run again.");
            }

            await Task.Delay(Interval, clock, stoppingToken);
        }
    }
}
