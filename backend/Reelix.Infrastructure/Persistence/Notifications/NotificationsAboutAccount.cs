using Microsoft.EntityFrameworkCore;
using Reelix.Application.Notifications;

namespace Reelix.Infrastructure.Persistence.Notifications;

/// <summary>
/// Removes from an inbox the notifications another account caused (spec 0030, R8). The social events outbox
/// links a notification to the account that acted (ADR 0007, E1), as the account erasure does.
/// </summary>
public sealed class NotificationsAboutAccount(ReelixDbContext dbContext) : INotificationsAboutAccount
{
    public async Task RemoveAsync(Guid recipientAccountId, Guid aboutAccountId, CancellationToken cancellationToken)
    {
        var sourceKeys = dbContext.SocialEvents
            .Where(item => item.ActorAccountId == aboutAccountId && item.RecipientAccountId == recipientAccountId)
            .Select(item => "social:" + item.Id.ToString());
        await dbContext.UserNotifications
            .Where(item => item.AccountId == recipientAccountId && sourceKeys.Contains(item.SourceKey))
            .ExecuteDeleteAsync(cancellationToken);
    }
}
