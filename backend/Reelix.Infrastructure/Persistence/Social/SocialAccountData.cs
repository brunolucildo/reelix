using Microsoft.EntityFrameworkCore;
using Reelix.Application.Authentication;
using Reelix.Application.Users;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Social;

/// <summary>
/// Social's share of the account export and erasure: friendships and the social events outbox
/// (spec 0027). The export names the other person only by the display name the caller already sees.
/// </summary>
public sealed class SocialAccountData(ReelixDbContext dbContext, IUserProfileDirectory profiles) : IAccountDataContributor
{
    public string Section => "social";

    /// <summary>After Notifications, which reads the events outbox to find the notifications about the account.</summary>
    public int Order => 100;

    public async Task<object> ExportAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var relationships = await dbContext.FriendRelationships.AsNoTracking()
            .Where(item => item.FirstAccountId == accountId || item.SecondAccountId == accountId)
            .OrderBy(item => item.CreatedAt).ThenBy(item => item.Id)
            .ToArrayAsync(cancellationToken);
        var others = relationships
            .Select(item => item.FirstAccountId == accountId ? item.SecondAccountId : item.FirstAccountId)
            .ToArray();
        var cards = await profiles.GetCardsAsync(others, cancellationToken);
        var friendships = relationships.Select(item =>
        {
            var other = item.FirstAccountId == accountId ? item.SecondAccountId : item.FirstAccountId;
            return new
            {
                Status = item.Status.ToString(),
                Direction = item.RequesterAccountId == accountId ? "sent" : "received",
                DisplayName = DisplayNamePolicy.Shown(cards.GetValueOrDefault(other)?.DisplayName),
                item.CreatedAt,
                item.UpdatedAt,
            };
        }).ToArray();
        return new { friendships };
    }

    public async Task EraseAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await dbContext.FriendRelationships
            .Where(item => item.FirstAccountId == accountId || item.SecondAccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.SocialEvents
            .Where(item => item.ActorAccountId == accountId || item.RecipientAccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
