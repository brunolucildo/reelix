using Reelix.Application.Authentication;
using Reelix.Application.Common;
using Reelix.Application.Notifications;
using Reelix.Application.Social;
using Reelix.Application.Users;
using Reelix.Domain.Moderation;
using Reelix.Domain.Users;

namespace Reelix.Application.Moderation;

public sealed record BlockPersonResult(bool Blocked);

/// <summary>
/// <c>PUT /blocks/{accountId}</c>: the caller blocks another active account (spec 0030, R7 and R9). The
/// friendship or pending request ends and the notifications about that person leave the caller's inbox.
/// Blocking again is the same result; a missing, deactivated or own account is "not found".
/// </summary>
public sealed class BlockPersonUseCase(
    IUserAccountRepository accounts,
    IBlockStore blocks,
    IFriendshipTerminator friendships,
    INotificationsAboutAccount notifications,
    TimeProvider clock)
{
    public async Task<BlockPersonResult> ExecuteAsync(
        BlockPersonCommand command,
        CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        if (command.TargetAccountId == account.Id)
        {
            return new BlockPersonResult(false);
        }

        var target = await accounts.FindByIdAsync(command.TargetAccountId, cancellationToken);
        if (target is null || target.IsDeactivated)
        {
            return new BlockPersonResult(false);
        }

        await blocks.AddIfMissingAsync(Block.Create(account.Id, target.Id, clock.GetUtcNow()), cancellationToken);
        await friendships.EndBetweenAsync(account.Id, target.Id, cancellationToken);
        await notifications.RemoveAsync(account.Id, target.Id, cancellationToken);
        return new BlockPersonResult(true);
    }
}

/// <summary><c>DELETE /blocks/{accountId}</c>: the caller lifts their block; lifting a block that does not exist is the same result.</summary>
public sealed class UnblockPersonUseCase(IUserAccountRepository accounts, IBlockStore blocks)
{
    public async Task ExecuteAsync(UnblockPersonCommand command, CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        await blocks.RemoveAsync(account.Id, command.TargetAccountId, cancellationToken);
    }
}

/// <summary>
/// <c>GET /blocks</c>: one page of the people the caller blocked, newest first, with the name they show. An
/// account that was erased shows as the anonymous name so it can still be unblocked.
/// </summary>
public sealed class GetBlockedPeopleUseCase(
    IUserAccountRepository accounts,
    IBlockStore blocks,
    IUserProfileDirectory profiles)
{
    public async Task<BlockedPeoplePage> ExecuteAsync(
        GetBlockedPeopleQuery query,
        CancellationToken cancellationToken)
    {
        PageRequest.Validate(query.Page, query.PageSize, PagePolicy.Moderation);
        var account = await accounts.EnsureAsync(query.SubjectId, cancellationToken);
        var page = await blocks.ListByBlockerAsync(account.Id, query.Page, query.PageSize, cancellationToken);
        var cards = await profiles.GetCardsAsync(
            page.Items.Select(block => block.BlockedAccountId).ToArray(),
            cancellationToken);
        var people = page.Items
            .Select(block =>
            {
                var card = cards.GetValueOrDefault(block.BlockedAccountId);
                return new BlockedPerson(
                    block.BlockedAccountId,
                    DisplayNamePolicy.Shown(card?.DisplayName),
                    card?.AvatarKey,
                    block.CreatedAt);
            })
            .ToArray();
        return new BlockedPeoplePage(people, query.Page, query.PageSize, page.TotalCount);
    }
}
