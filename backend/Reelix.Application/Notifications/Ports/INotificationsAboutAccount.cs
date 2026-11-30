namespace Reelix.Application.Notifications;

/// <summary>
/// Port Notifications exposes to Moderation: when one person blocks another, the notifications the
/// blocker already received because of the other person leave their inbox (spec 0030, R8).
/// </summary>
public interface INotificationsAboutAccount
{
    /// <summary>Removes from the recipient's inbox the notifications caused by the other account (idempotent).</summary>
    Task RemoveAsync(Guid recipientAccountId, Guid aboutAccountId, CancellationToken cancellationToken);
}
