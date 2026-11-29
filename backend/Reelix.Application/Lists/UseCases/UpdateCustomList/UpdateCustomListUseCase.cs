using Reelix.Application.Authentication;

namespace Reelix.Application.Lists;

/// <summary><c>PUT /lists/{listId}</c>: renames or re-describes a private list.</summary>
public sealed class UpdateCustomListUseCase(
    IUserAccountRepository accounts,
    ICustomLists lists)
{
    public async Task<UpdateCustomListResult> ExecuteAsync(
        UpdateCustomListCommand command,
        CancellationToken cancellationToken)
    {
        if (command.List is null)
        {
            throw new ArgumentException("Informe os dados da lista.", nameof(command));
        }

        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        return new UpdateCustomListResult(await lists.UpdateAsync(
            account.Id,
            command.ListId,
            command.List,
            cancellationToken));
    }
}
