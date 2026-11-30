using Microsoft.EntityFrameworkCore;
using Reelix.Application.Social;

namespace Reelix.Infrastructure.Persistence.Social;

/// <summary>Removes the relationship of a pair when one blocks the other (spec 0030, R9).</summary>
public sealed class FriendshipTerminator(ReelixDbContext dbContext) : IFriendshipTerminator
{
    public async Task EndBetweenAsync(Guid firstAccountId, Guid secondAccountId, CancellationToken cancellationToken)
    {
        var (first, second) = firstAccountId.CompareTo(secondAccountId) < 0
            ? (firstAccountId, secondAccountId)
            : (secondAccountId, firstAccountId);
        await dbContext.FriendRelationships
            .Where(relationship => relationship.FirstAccountId == first && relationship.SecondAccountId == second)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
