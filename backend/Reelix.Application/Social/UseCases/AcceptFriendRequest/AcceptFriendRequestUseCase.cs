using Reelix.Application.Authentication;
using Reelix.Domain.Social;

namespace Reelix.Application.Social;

/// <summary>
/// <c>PUT /social/friend-requests/{id}/accept</c>: the addressee accepts a pending request; the
/// requester is told by a <c>friend.accepted</c> event saved in the same transaction.
/// </summary>
public sealed class AcceptFriendRequestUseCase(
    IUserAccountRepository accounts,
    IFriendRelationshipStore relationships,
    TimeProvider clock)
{
    public async Task<AcceptFriendRequestResult> ExecuteAsync(
        AcceptFriendRequestCommand command,
        CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        var relationship = await relationships.FindAsync(command.RelationshipId, cancellationToken);
        if (relationship is null || !relationship.Includes(account.Id))
        {
            return new AcceptFriendRequestResult(null);
        }

        var now = clock.GetUtcNow();
        FriendshipTransitions.Apply(() => relationship.Accept(account.Id, now));
        await relationships.SaveTransitionAsync(
            relationship,
            SocialEvent.Create(
                SocialEventType.FriendAccepted,
                account.Id,
                relationship.OtherAccount(account.Id),
                clock.GetUtcNow()),
            cancellationToken);
        return new AcceptFriendRequestResult(relationship.ToAction());
    }
}
