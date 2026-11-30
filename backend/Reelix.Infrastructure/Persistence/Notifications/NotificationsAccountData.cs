using Microsoft.EntityFrameworkCore;
using Reelix.Application.Authentication;

namespace Reelix.Infrastructure.Persistence.Notifications;

/// <summary>
/// Notifications' share of the account export and erasure (spec 0027): preferences, the inbox and the
/// registered devices (never the push tokens). The erasure also removes the notifications other people
/// received because of this account, found through the social events outbox (ADR 0007, E1).
/// </summary>
public sealed class NotificationsAccountData(ReelixDbContext dbContext) : IAccountDataContributor
{
    public string Section => "notifications";

    public async Task<object> ExportAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var preferences = await dbContext.NotificationPreferences.AsNoTracking()
            .Where(item => item.AccountId == accountId)
            .Select(item => new { item.SocialEnabled, item.NewEpisodeEnabled, item.PremiereEnabled })
            .SingleOrDefaultAsync(cancellationToken);
        var inbox = await dbContext.UserNotifications.AsNoTracking()
            .Where(item => item.AccountId == accountId)
            .OrderBy(item => item.CreatedAt).ThenBy(item => item.Id)
            .Select(item => new
            {
                Category = item.Category.ToString(),
                item.Title,
                item.Body,
                item.DeepLink,
                item.CreatedAt,
                item.ReadAt,
            })
            .ToArrayAsync(cancellationToken);
        var devices = await dbContext.NotificationDevices.AsNoTracking()
            .Where(item => item.AccountId == accountId)
            .OrderBy(item => item.CreatedAt)
            .Select(item => new { Platform = item.Platform.ToString(), item.IsActive, item.CreatedAt, item.LastRegisteredAt })
            .ToArrayAsync(cancellationToken);
        return new { preferences, inbox, devices };
    }

    public async Task EraseAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var sourceKeysOfTheAccount = dbContext.SocialEvents
            .Where(item => item.ActorAccountId == accountId)
            .Select(item => "social:" + item.Id.ToString());
        await dbContext.UserNotifications
            .Where(item => item.AccountId == accountId || sourceKeysOfTheAccount.Contains(item.SourceKey))
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.NotificationDevices.Where(item => item.AccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.NotificationPreferences.Where(item => item.AccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
