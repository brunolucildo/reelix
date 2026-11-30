using Reelix.Application.Authentication;

namespace Reelix.Api.Authentication.Workers;

/// <summary>
/// Runs one <see cref="PurgeDeletedAccountsUseCase"/> cycle per hour (spec 0027, R8). A failure of one
/// account is logged by its id only and retried in the next cycle; the host never goes down for it.
/// </summary>
public sealed class AccountPurgeWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<AccountPurgeWorker> logger,
    TimeProvider clock) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var useCase = scope.ServiceProvider.GetRequiredService<PurgeDeletedAccountsUseCase>();
                var result = await useCase.ExecuteAsync(stoppingToken);
                if (result.Purged > 0)
                {
                    logger.LogInformation("Account purge erased {Count} account(s).", result.Purged);
                }

                foreach (var failure in result.Failures)
                {
                    // The account id and the error only: no e-mail, name or content.
                    logger.LogError(failure.Error, "Account purge failed for account {AccountId}; it stays pending.", failure.AccountId);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Account purge cycle failed; it will run again.");
            }

            await Task.Delay(Interval, clock, stoppingToken);
        }
    }
}
