using Reelix.Application.Authentication;

namespace Reelix.Application.Lists;

/// <summary><c>PUT /lists/{listId}/titles/{titleId}</c>: appends a catalog title to a private list.</summary>
public sealed class AddCustomListTitleUseCase(
    IUserAccountRepository accounts,
    ListedTitles titles,
    ICustomListTitles listTitles)
{
    public async Task<AddCustomListTitleResult> ExecuteAsync(
        AddCustomListTitleCommand command,
        CancellationToken cancellationToken)
    {
        var contentType = await titles.RequireAsync(command.TitleId, command.ContentType, cancellationToken);
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        return new AddCustomListTitleResult(await listTitles.AddAsync(
            account.Id,
            command.ListId,
            command.TitleId,
            contentType,
            cancellationToken));
    }
}
