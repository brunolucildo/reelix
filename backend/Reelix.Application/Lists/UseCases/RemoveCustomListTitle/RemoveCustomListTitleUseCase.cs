using Reelix.Application.Authentication;

namespace Reelix.Application.Lists;

/// <summary><c>DELETE /lists/{listId}/titles/{titleId}</c>: removes a title from a private list.</summary>
public sealed class RemoveCustomListTitleUseCase(
    IUserAccountRepository accounts,
    ICustomListTitles listTitles)
{
    public async Task<RemoveCustomListTitleResult> ExecuteAsync(
        RemoveCustomListTitleCommand command,
        CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        return new RemoveCustomListTitleResult(await listTitles.RemoveAsync(
            account.Id,
            command.ListId,
            command.TitleId,
            cancellationToken));
    }
}
