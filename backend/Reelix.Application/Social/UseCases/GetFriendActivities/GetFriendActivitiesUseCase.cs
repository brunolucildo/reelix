using Reelix.Application.Authentication;

namespace Reelix.Application.Social;

/// <summary>
/// <c>GET /social/friends/{accountId}/activities</c>: the shared activity of one accepted friend
/// (empty for anyone else). It never writes.
/// </summary>
public sealed class GetFriendActivitiesUseCase(
    IUserAccountRepository accounts,
    SocialTimeline timeline)
{
    public async Task<GetFriendActivitiesResult> ExecuteAsync(
        GetFriendActivitiesQuery query,
        CancellationToken cancellationToken)
    {
        var cursor = SocialCursors.Decode(query.Cursor);
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        return new GetFriendActivitiesResult(account is null
            ? new SocialActivityPage([], null)
            : await timeline.GetPageAsync(account.Id, cursor, query.FriendAccountId, cancellationToken));
    }
}
