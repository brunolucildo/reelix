using Reelix.Application.Authentication;
using Reelix.Application.Common;

namespace Reelix.Application.Lists;

/// <summary><c>GET /lists</c>: a page of the private lists. It never writes.</summary>
public sealed class GetCustomListsUseCase(
    IUserAccountRepository accounts,
    ICustomLists lists)
{
    public async Task<GetCustomListsResult> ExecuteAsync(
        GetCustomListsQuery query,
        CancellationToken cancellationToken)
    {
        PageRequest.Validate(query.Page, query.PageSize, PagePolicy.Lists);
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        return new GetCustomListsResult(account is null
            ? PagedCustomLists.Empty(query.Page, query.PageSize)
            : await lists.GetPageAsync(account.Id, query.Page, query.PageSize, cancellationToken));
    }
}
