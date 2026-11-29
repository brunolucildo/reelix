using Reelix.Application.Authentication;

namespace Reelix.Application.Social;

/// <summary><c>DELETE /social/friend-requests/{id}</c>: the requester withdraws a pending request.</summary>
public sealed class CancelFriendRequestUseCase(
    IUserAccountRepository accounts,
    IFriendRelationshipStore relationships,
    TimeProvider clock)
{
    public async Task<CancelFriendRequestResult> ExecuteAsync(
        CancelFriendRequestCommand command,
        CancellationToken cancellationToken)
    {
        var relationship = await relationships.FindAsync(command.RelationshipId, cancellationToken);
        if (relationship is null)
        {
            return new CancelFriendRequestResult(null);
        }

        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        if (!relationship.Includes(account.Id))
        {
            return new CancelFriendRequestResult(null);
        }

        FriendshipTransitions.Apply(() => relationship.Cancel(account.Id, clock.GetUtcNow()));
        await relationships.SaveTransitionAsync(relationship, null, cancellationToken);
        return new CancelFriendRequestResult(relationship.ToAction());
    }
}
