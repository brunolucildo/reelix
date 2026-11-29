using Reelix.Application.Authentication;

namespace Reelix.Application.Social;

/// <summary><c>DELETE /social/friends/{id}</c>: either friend ends an accepted friendship.</summary>
public sealed class RemoveFriendUseCase(
    IUserAccountRepository accounts,
    IFriendRelationshipStore relationships,
    TimeProvider clock)
{
    public async Task<RemoveFriendResult> ExecuteAsync(
        RemoveFriendCommand command,
        CancellationToken cancellationToken)
    {
        var relationship = await relationships.FindAsync(command.RelationshipId, cancellationToken);
        if (relationship is null)
        {
            return new RemoveFriendResult(null);
        }

        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        if (!relationship.Includes(account.Id))
        {
            return new RemoveFriendResult(null);
        }

        FriendshipTransitions.Apply(() => relationship.Remove(account.Id, clock.GetUtcNow()));
        await relationships.SaveTransitionAsync(relationship, null, cancellationToken);
        return new RemoveFriendResult(relationship.ToAction());
    }
}
