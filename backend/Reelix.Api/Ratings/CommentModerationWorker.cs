using Reelix.Application.Ratings;

namespace Reelix.Api.Ratings;

public sealed class CommentModerationWorker(
    IServiceScopeFactory scopeFactory,
    ICommentModerationConfiguration configuration,
    ILogger<CommentModerationWorker> logger,
    TimeProvider clock) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            if (configuration.IsEnabled)
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var useCase = scope.ServiceProvider
                        .GetRequiredService<ProcessCommentModerationUseCase>();
                    await useCase.ExecuteAsync(new ProcessCommentModerationCommand(), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        exception,
                        "Comment moderation batch failed; queued comments will be retried.");
                }
            }

            await Task.Delay(
                configuration.IsEnabled
                    ? TimeSpan.FromSeconds(30)
                    : TimeSpan.FromMinutes(1), clock, stoppingToken);
        }
    }
}
