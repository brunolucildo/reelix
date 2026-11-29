namespace Reelix.Application.Tracking;

/// <summary>Port exposed by Tracking: whether an account has watched an episode.</summary>
public interface IEpisodeTrackingLookup
{
    Task<bool> IsEpisodeTrackedAsync(
        Guid accountId,
        Guid episodeId,
        CancellationToken cancellationToken);
}
