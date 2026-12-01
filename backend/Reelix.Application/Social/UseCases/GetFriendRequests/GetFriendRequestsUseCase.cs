using Reelix.Application.Authentication;
using Reelix.Application.Users;
using Reelix.Domain.Users;

namespace Reelix.Application.Social;

/// <summary><c>GET /social/friend-requests</c>: pending requests received (default) or sent, 20 per page. It never writes.</summary>
public sealed class GetFriendRequestsUseCase(
    IUserAccountRepository accounts,
    IFriendRelationshipReader relationships,
    IUserProfileDirectory profiles,
    IInactiveAccountDirectory inactive)
{
    public const int PageSize = 20;

    public async Task<GetFriendRequestsResult> ExecuteAsync(
        GetFriendRequestsQuery query,
        CancellationToken cancellationToken)
    {
        var cursor = SocialCursors.Decode(query.Cursor);
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        if (account is null)
        {
            return new GetFriendRequestsResult(new SocialPage<FriendRequest>([], null));
        }

        var requests = await relationships.GetRequestsPageAsync(
            account.Id,
            query.Incoming,
            cursor,
            PageSize + 1,
            cancellationToken);
        var page = requests.Take(PageSize).ToArray();
        var inactiveIds = await inactive.GetInactiveAsync(page.Select(item => item.OtherAccountId).ToArray(), cancellationToken);
        var cards = await profiles.GetCardsAsync(page.Select(item => item.OtherAccountId).ToArray(), cancellationToken);
        return new GetFriendRequestsResult(new SocialPage<FriendRequest>(
            page.Where(item => !inactiveIds.Contains(item.OtherAccountId)).Select(item => new FriendRequest(
                    item.RelationshipId,
                    item.OtherAccountId,
                    DisplayNamePolicy.Shown(cards.GetValueOrDefault(item.OtherAccountId)?.DisplayName),
                    item.CreatedAt,
                    cards.GetValueOrDefault(item.OtherAccountId)?.AvatarKey))
                .ToArray(),
            requests.Count > PageSize && page.Length > 0
                ? SocialCursors.Encode(page[^1].CreatedAt, page[^1].RelationshipId)
                : null));
    }
}
