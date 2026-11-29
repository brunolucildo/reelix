using Reelix.Application.Authentication;
using Reelix.Application.Users;

namespace Reelix.Application.Lists;

/// <summary>
/// <c>PUT /favorites/{titleId}</c>: the title must exist in the catalog; the account and its
/// preferences row (owner of the favorites) are ensured as explicit steps before the write.
/// </summary>
public sealed class AddFavoriteUseCase(
    IUserAccountRepository accounts,
    IUserPreferencesProvisioner preferences,
    ListedTitles titles,
    IFavoriteTitles favorites)
{
    public async Task<AddFavoriteResult> ExecuteAsync(
        AddFavoriteCommand command,
        CancellationToken cancellationToken)
    {
        var contentType = await titles.RequireAsync(command.TitleId, command.ContentType, cancellationToken);
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        await preferences.EnsureAsync(account.Id, cancellationToken);
        return new AddFavoriteResult(await favorites.AddAsync(
            account.Id,
            command.TitleId,
            contentType,
            cancellationToken));
    }
}
