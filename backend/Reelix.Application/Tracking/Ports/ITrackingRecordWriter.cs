using Reelix.Domain.Tracking;

namespace Reelix.Application.Tracking;

/// <summary>Writes the watch records of an account.</summary>
public interface ITrackingRecordWriter
{
    /// <summary>
    /// Adds the record, or corrects the date of the one the account already has for the target.
    /// Concurrent adds of the same target resolve to one row; a concurrent row of another kind or
    /// series is a <see cref="TrackingSeriesMismatchException"/>.
    /// </summary>
    Task<TrackingRecord> AddOrUpdateAsync(
        TrackingRecord record,
        CancellationToken cancellationToken);

    Task RemoveAsync(
        TrackingRecord record,
        CancellationToken cancellationToken);
}
