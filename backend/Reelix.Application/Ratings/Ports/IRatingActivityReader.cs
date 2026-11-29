using Reelix.Application.Common;

namespace Reelix.Application.Ratings;

/// <summary>A public rating, at the moment it was last updated; the type is <c>movie</c>, <c>series</c> or <c>episode</c>.</summary>
public sealed record RatingActivity(
    Guid Id,
    Guid AccountId,
    Guid TargetId,
    string TargetType,
    DateTimeOffset OccurredAt);

/// <summary>
/// Port exposed by Ratings to Social: the public ratings of several accounts, each from the start
/// of its own window, newest first by <c>(updated at, id)</c>.
/// </summary>
public interface IRatingActivityReader
{
    Task<IReadOnlyList<RatingActivity>> GetActivitiesAsync(
        IReadOnlyCollection<ActivityWindow> windows,
        TimelinePosition? before,
        int limit,
        CancellationToken cancellationToken);
}
