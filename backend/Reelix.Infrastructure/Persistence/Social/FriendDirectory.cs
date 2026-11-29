using Microsoft.EntityFrameworkCore;
using Reelix.Application.Notifications;
using Reelix.Application.Social;
using Reelix.Domain.Social;

namespace Reelix.Infrastructure.Persistence.Social;

/// <summary>
/// The friendship facts Social exposes to the other modules: the accepted friends of an account
/// (Gamification) and the relationship between two accounts (Notifications).
/// </summary>
public sealed class FriendDirectory(ReelixDbContext dbContext) : IFriendDirectory, IFriendships
{
    public async Task<IReadOnlyList<Guid>> GetAcceptedFriendIdsAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        await dbContext.FriendRelationships
            .AsNoTracking()
            .Where(relationship =>
                relationship.Status == FriendRelationshipStatus.Accepted &&
                (relationship.FirstAccountId == accountId ||
                 relationship.SecondAccountId == accountId))
            .Select(relationship =>
                relationship.FirstAccountId == accountId
                    ? relationship.SecondAccountId
                    : relationship.FirstAccountId)
            .ToArrayAsync(cancellationToken);

    public Task<FriendRelationship?> FindBetweenAsync(
        Guid firstAccountId,
        Guid secondAccountId,
        CancellationToken cancellationToken) =>
        dbContext.FriendRelationships
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.FirstAccountId == firstAccountId && item.SecondAccountId == secondAccountId ||
                    item.FirstAccountId == secondAccountId && item.SecondAccountId == firstAccountId,
                cancellationToken);
}
