using Reelix.Application.Authentication;
using Reelix.Application.Moderation;
using Reelix.Application.Users;

namespace Reelix.Application.Social;

/// <summary>
/// <c>GET /social/users</c>: discoverable profiles whose name starts with the query (2–50
/// characters), with the caller's relationship to each. It never writes.
/// </summary>
public sealed class SearchSocialUsersUseCase(
    IUserAccountRepository accounts,
    IUserProfileDirectory profiles,
    IFriendRelationshipReader relationships,
    IBlockDirectory blocks)
{
    public async Task<SearchSocialUsersResult> ExecuteAsync(
        SearchSocialUsersQuery query,
        CancellationToken cancellationToken)
    {
        var normalizedQuery = query.Query.Trim();
        if (normalizedQuery.Length is < 2 or > 50)
        {
            throw new ArgumentException("A busca deve conter entre 2 e 50 caracteres.", nameof(query.Query));
        }

        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        var accountId = account?.Id ?? Guid.Empty;
        var found = await profiles.SearchDiscoverableAsync(
            accountId,
            normalizedQuery,
            Math.Clamp(query.Limit, 1, 25),
            cancellationToken);
        if (account is not null)
        {
            // People blocked in either direction are not found (spec 0030, R8).
            var hidden = await blocks.GetBlockedWithAsync(accountId, cancellationToken);
            found = found.Where(card => !hidden.Contains(card.AccountId)).ToArray();
        }

        if (found.Count == 0)
        {
            return new SearchSocialUsersResult([]);
        }

        var related = account is null
            ? new Dictionary<Guid, RelationshipView>()
            : await relationships.GetWithAsync(
                accountId,
                found.Select(card => card.AccountId).ToArray(),
                cancellationToken);
        return new SearchSocialUsersResult(found
            .Select(card =>
            {
                related.TryGetValue(card.AccountId, out var relationship);
                return new SocialUser(
                    card.AccountId,
                    card.DisplayName!,
                    relationship?.Status.ToApplication(),
                    relationship?.RelationshipId,
                    relationship?.RequesterAccountId == accountId,
                    card.AvatarKey);
            })
            .ToArray());
    }
}
