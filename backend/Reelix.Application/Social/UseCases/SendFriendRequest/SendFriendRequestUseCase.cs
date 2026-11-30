using Reelix.Application.Authentication;
using Reelix.Application.Moderation;
using Reelix.Application.Users;
using Reelix.Domain.Social;
using Reelix.Domain.Users;

namespace Reelix.Application.Social;

/// <summary>
/// <c>POST /social/friend-requests</c>: the caller asks a discoverable profile for friendship. A
/// pair that related before restarts its row; the addressee is told by a <c>friend.requested</c>
/// event saved in the same transaction. A concurrent duplicate is a 409.
/// </summary>
public sealed class SendFriendRequestUseCase(
    IUserAccountRepository accounts,
    IUserProfileDirectory profiles,
    IFriendRelationshipStore relationships,
    IBlockDirectory blocks,
    TimeProvider clock)
{
    public async Task<SendFriendRequestResult> ExecuteAsync(
        SendFriendRequestCommand command,
        CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        if ((await blocks.GetBlockedWithAsync(account.Id, cancellationToken)).Contains(command.TargetAccountId))
        {
            // Blocked in either direction: the same "not found" as a profile that cannot be asked (spec 0030, R8).
            return new SendFriendRequestResult(null);
        }

        var target = (await profiles.GetCardsAsync([command.TargetAccountId], cancellationToken))
            .GetValueOrDefault(command.TargetAccountId);
        if (target is null || !ProfileDiscovery.Allows(target.ProfileIsPublic, target.IsDiscoverable))
        {
            return new SendFriendRequestResult(null);
        }

        var now = clock.GetUtcNow();
        var relationship = await relationships.FindBetweenAsync(account.Id, command.TargetAccountId, cancellationToken);
        var isNew = relationship is null;
        if (relationship is null)
        {
            relationship = FriendRelationship.Create(account.Id, command.TargetAccountId, now);
        }
        else
        {
            var existing = relationship;
            FriendshipTransitions.Apply(() => existing.StartRequest(account.Id, command.TargetAccountId, now));
        }

        await relationships.SaveRequestAsync(
            relationship,
            isNew,
            SocialEvent.Create(SocialEventType.FriendRequested, account.Id, command.TargetAccountId, now),
            cancellationToken);
        return new SendFriendRequestResult(relationship.ToAction());
    }
}
