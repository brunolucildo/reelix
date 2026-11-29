using Reelix.Application.Authentication;
using Reelix.Application.Common;

namespace Reelix.Application.Lists;

/// <summary><c>GET /watchlist</c>: a page of the watchlist. It never writes.</summary>
public sealed class GetWatchlistUseCase(
    IUserAccountRepository accounts,
    IWatchlistTitles watchlist)
{
    public async Task<GetWatchlistResult> ExecuteAsync(
        GetWatchlistQuery query,
        CancellationToken cancellationToken)
    {
        PageRequest.Validate(query.Page, query.PageSize, PagePolicy.Lists);
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        return new GetWatchlistResult(account is null
            ? PagedTitleList.Empty(query.Page, query.PageSize)
            : await watchlist.GetPageAsync(
                account.Id,
                query.Page,
                query.PageSize,
                query.OldestFirst,
                cancellationToken));
    }
}
