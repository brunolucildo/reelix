using Reelix.Application.Authentication;
using Reelix.Application.Common;

namespace Reelix.Application.Lists;

/// <summary><c>GET /favorites</c>: a page of favorites. It never writes: no account, no favorites.</summary>
public sealed class GetFavoritesUseCase(
    IUserAccountRepository accounts,
    IFavoriteTitles favorites)
{
    public async Task<GetFavoritesResult> ExecuteAsync(
        GetFavoritesQuery query,
        CancellationToken cancellationToken)
    {
        PageRequest.Validate(query.Page, query.PageSize, PagePolicy.Lists);
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        return new GetFavoritesResult(account is null
            ? PagedTitleList.Empty(query.Page, query.PageSize)
            : await favorites.GetPageAsync(account.Id, query.Page, query.PageSize, cancellationToken));
    }
}
