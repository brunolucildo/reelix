using Reelix.Application.Common;

namespace Reelix.Application.Tracking;

/// <summary>A watched movie or episode, as the moment it was recorded.</summary>
public sealed record TrackingActivity(
    Guid Id,
    Guid AccountId,
    bool IsMovie,
    Guid TargetId,
    DateTimeOffset OccurredAt);

/// <summary>
/// Port exposed by Tracking to Social: the watch activity of several accounts, each from the start
/// of its own window, newest first by <c>(recorded at, id)</c>.
/// </summary>
public interface ITrackingActivityReader
{
    Task<IReadOnlyList<TrackingActivity>> GetActivitiesAsync(
        IReadOnlyCollection<ActivityWindow> windows,
        TimelinePosition? before,
        int limit,
        CancellationToken cancellationToken);
}
