using Reelix.Application.Authentication;
using Reelix.Application.Common;

namespace Reelix.Application.Lists;

/// <summary><c>GET /lists/{listId}</c>: one private list with a page of its titles. It never writes.</summary>
public sealed class GetCustomListUseCase(
    IUserAccountRepository accounts,
    ICustomLists lists)
{
    public async Task<GetCustomListResult> ExecuteAsync(
        GetCustomListQuery query,
        CancellationToken cancellationToken)
    {
        PageRequest.Validate(query.Page, query.PageSize, PagePolicy.Lists);
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        return new GetCustomListResult(account is null
            ? null
            : await lists.GetAsync(account.Id, query.ListId, query.Page, query.PageSize, cancellationToken));
    }
}
