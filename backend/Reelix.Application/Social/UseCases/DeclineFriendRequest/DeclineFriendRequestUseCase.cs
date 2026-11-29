using Reelix.Application.Authentication;

namespace Reelix.Application.Social;

/// <summary><c>PUT /social/friend-requests/{id}/decline</c>: the addressee declines a pending request; nobody is notified.</summary>
public sealed class DeclineFriendRequestUseCase(
    IUserAccountRepository accounts,
    IFriendRelationshipStore relationships,
    TimeProvider clock)
{
    public async Task<DeclineFriendRequestResult> ExecuteAsync(
        DeclineFriendRequestCommand command,
        CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        var relationship = await relationships.FindAsync(command.RelationshipId, cancellationToken);
        if (relationship is null || !relationship.Includes(account.Id))
        {
            return new DeclineFriendRequestResult(null);
        }

        FriendshipTransitions.Apply(() => relationship.Decline(account.Id, clock.GetUtcNow()));
        await relationships.SaveTransitionAsync(relationship, null, cancellationToken);
        return new DeclineFriendRequestResult(relationship.ToAction());
    }
}
