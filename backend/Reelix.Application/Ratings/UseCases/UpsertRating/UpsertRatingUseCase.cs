using Reelix.Application.Authentication;
using Reelix.Application.Tracking;
using Reelix.Domain.Ratings;

namespace Reelix.Application.Ratings;

/// <summary>
/// <c>PUT /ratings/{type}/{id}</c>: creates or updates the caller's rating of a catalog target; an
/// episode can be rated only after it is marked as watched. Returns the updated summary.
/// </summary>
public sealed class UpsertRatingUseCase(
    IUserAccountRepository accounts,
    ReviewTargets targets,
    IEpisodeTrackingLookup episodeTracking,
    IRatingStore ratings,
    TimeProvider clock)
{
    public async Task<UpsertRatingResult> ExecuteAsync(
        UpsertRatingCommand command,
        CancellationToken cancellationToken)
    {
        await targets.ValidateAsync(command.TargetId, command.TargetType, command.SeriesId, cancellationToken);
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        if (command.TargetType == RatingTargetType.Episode &&
            !await episodeTracking.IsEpisodeTrackedAsync(account.Id, command.TargetId, cancellationToken))
        {
            throw new ArgumentException(
                "Marque o episódio como assistido antes de avaliá-lo.",
                nameof(command.TargetId));
        }

        var rating = UserRating.Create(
            account.Id,
            command.TargetId,
            command.TargetType.ToDomain(),
            command.SeriesId,
            command.Score,
            command.Audience.ToDomain(),
            clock.GetUtcNow());
        await ratings.UpsertAsync(rating, cancellationToken);
        var statistics = await ratings.GetStatisticsAsync(
            account.Id,
            command.TargetId,
            command.TargetType.ToDomain(),
            cancellationToken);
        return new UpsertRatingResult(statistics.ToSummary(command.TargetId, command.TargetType));
    }
}
