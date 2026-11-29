using Reelix.Application.Authentication;

namespace Reelix.Application.Social;

/// <summary><c>GET /social/feed</c>: the shared activity of all accepted friends (<see cref="SocialTimeline"/>). It never writes.</summary>
public sealed class GetSocialFeedUseCase(
    IUserAccountRepository accounts,
    SocialTimeline timeline)
{
    public async Task<GetSocialFeedResult> ExecuteAsync(
        GetSocialFeedQuery query,
        CancellationToken cancellationToken)
    {
        var cursor = SocialCursors.Decode(query.Cursor);
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        return new GetSocialFeedResult(account is null
            ? new SocialActivityPage([], null)
            : await timeline.GetPageAsync(account.Id, cursor, null, cancellationToken));
    }
}
