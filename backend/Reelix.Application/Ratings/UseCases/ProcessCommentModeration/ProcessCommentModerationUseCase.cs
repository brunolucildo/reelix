using Microsoft.Extensions.Logging;
using Reelix.Application.Errors;

namespace Reelix.Application.Ratings;

/// <summary>
/// The comment moderation worker: claims up to five pending comments with a two-minute lease,
/// classifies each one and completes it; when the classifier fails, a new attempt is recorded one
/// minute later and the third failure publishes the comment as a possible spoiler. Logs never
/// carry the comment text.
/// </summary>
public sealed class ProcessCommentModerationUseCase(
    ICommentModerationQueue queue,
    ICommentSpoilerClassifier classifier,
    ILogger<ProcessCommentModerationUseCase> logger,
    TimeProvider clock)
{
    public const int BatchSize = 5;

    public const int MaxAttempts = 3;

    public static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(2);

    public static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(1);

    public async Task<ProcessCommentModerationResult> ExecuteAsync(
        ProcessCommentModerationCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var workItems = await queue.ClaimAsync(BatchSize, clock.GetUtcNow(), LeaseDuration, cancellationToken);
        var completed = 0;
        var failed = 0;
        foreach (var workItem in workItems)
        {
            try
            {
                var classification = await classifier.ClassifyAsync(workItem.Content, cancellationToken);
                classification.EnsureValid();
                await queue.CompleteAsync(workItem, classification.PossibleSpoiler, clock.GetUtcNow(), cancellationToken);
                completed++;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (CommentClassificationFailedException exception)
            {
                Log(workItem, exception);
                await queue.FailAsync(workItem, MaxAttempts, clock.GetUtcNow().Add(RetryDelay), cancellationToken);
                failed++;
            }
        }

        return new ProcessCommentModerationResult(workItems.Count, completed, failed);
    }

    private void Log(ModerationWorkItem workItem, CommentClassificationFailedException exception)
    {
        var errorType = exception.InnerException?.GetType().Name ?? exception.GetType().Name;
        switch (exception.Kind)
        {
            case ExternalDependencyFailure.Timeout:
                logger.LogWarning(
                    "Spoiler analysis timed out for comment {CommentId} ({ErrorType}).",
                    workItem.CommentId,
                    errorType);
                break;
            case ExternalDependencyFailure.BadResponse:
                logger.LogWarning(
                    "Spoiler analysis returned an invalid response for comment {CommentId} ({ErrorType}).",
                    workItem.CommentId,
                    errorType);
                break;
            default:
                logger.LogWarning(
                    "Spoiler analysis failed for comment {CommentId} with HTTP transport error {ErrorType}.",
                    workItem.CommentId,
                    errorType);
                break;
        }
    }
}
