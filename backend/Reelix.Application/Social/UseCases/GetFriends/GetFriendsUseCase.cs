using Reelix.Application.Authentication;
using Reelix.Application.Users;
using Reelix.Domain.Users;

namespace Reelix.Application.Social;

/// <summary><c>GET /social/friends</c>: accepted friends, most recent first, 20 per page. It never writes.</summary>
public sealed class GetFriendsUseCase(
    IUserAccountRepository accounts,
    IFriendRelationshipReader relationships,
    IUserProfileDirectory profiles,
    IInactiveAccountDirectory inactive)
{
    public const int PageSize = 20;

    public async Task<GetFriendsResult> ExecuteAsync(
        GetFriendsQuery query,
        CancellationToken cancellationToken)
    {
        var cursor = SocialCursors.Decode(query.Cursor);
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        if (account is null)
        {
            return new GetFriendsResult(new SocialPage<FriendItem>([], null));
        }

        var friends = await relationships.GetFriendsPageAsync(account.Id, cursor, PageSize + 1, cancellationToken);
        var page = friends.Take(PageSize).ToArray();
        var inactiveIds = await inactive.GetInactiveAsync(page.Select(item => item.OtherAccountId).ToArray(), cancellationToken);
        var cards = await profiles.GetCardsAsync(page.Select(item => item.OtherAccountId).ToArray(), cancellationToken);
        return new GetFriendsResult(new SocialPage<FriendItem>(
            page.Where(item => !inactiveIds.Contains(item.OtherAccountId)).Select(item => new FriendItem(
                    item.RelationshipId,
                    item.OtherAccountId,
                    DisplayNamePolicy.Shown(cards.GetValueOrDefault(item.OtherAccountId)?.DisplayName),
                    item.UpdatedAt,
                    cards.GetValueOrDefault(item.OtherAccountId)?.AvatarKey))
                .ToArray(),
            friends.Count > PageSize && page.Length > 0
                ? SocialCursors.Encode(page[^1].UpdatedAt, page[^1].RelationshipId)
                : null));
    }
}
