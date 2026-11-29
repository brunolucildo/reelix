using Reelix.Application.Authentication;

namespace Reelix.Application.Lists;

/// <summary><c>POST /lists</c>: creates a private list for the account (ensured).</summary>
public sealed class CreateCustomListUseCase(
    IUserAccountRepository accounts,
    ICustomLists lists)
{
    public async Task<CreateCustomListResult> ExecuteAsync(
        CreateCustomListCommand command,
        CancellationToken cancellationToken)
    {
        if (command.List is null)
        {
            throw new ArgumentException("Informe os dados da lista.", nameof(command));
        }

        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        return new CreateCustomListResult(await lists.CreateAsync(account.Id, command.List, cancellationToken));
    }
}
