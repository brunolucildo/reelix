using Reelix.Application.Authentication;

namespace Reelix.Application.Lists;

/// <summary><c>DELETE /lists/{listId}</c>: deletes a private list (idempotent).</summary>
public sealed class DeleteCustomListUseCase(
    IUserAccountRepository accounts,
    ICustomLists lists)
{
    public async Task<DeleteCustomListResult> ExecuteAsync(
        DeleteCustomListCommand command,
        CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        return new DeleteCustomListResult(await lists.DeleteAsync(account.Id, command.ListId, cancellationToken));
    }
}
