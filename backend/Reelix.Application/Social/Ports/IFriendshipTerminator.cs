namespace Reelix.Application.Social;

/// <summary>
/// Port Social exposes to Moderation: when one person blocks another, the friendship or pending
/// request between them is removed (spec 0030, R9). Unblocking does not restore it.
/// </summary>
public interface IFriendshipTerminator
{
    /// <summary>Removes the relationship of the pair, in either direction and in any state (idempotent).</summary>
    Task EndBetweenAsync(Guid firstAccountId, Guid secondAccountId, CancellationToken cancellationToken);
}
