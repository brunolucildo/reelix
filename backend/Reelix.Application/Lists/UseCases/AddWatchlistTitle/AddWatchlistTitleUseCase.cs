using Reelix.Application.Authentication;

namespace Reelix.Application.Lists;

/// <summary><c>PUT /watchlist/{titleId}</c>: the title must exist in the catalog; the account is ensured.</summary>
public sealed class AddWatchlistTitleUseCase(
    IUserAccountRepository accounts,
    ListedTitles titles,
    IWatchlistTitles watchlist)
{
    public async Task<AddWatchlistTitleResult> ExecuteAsync(
        AddWatchlistTitleCommand command,
        CancellationToken cancellationToken)
    {
        var contentType = await titles.RequireAsync(command.TitleId, command.ContentType, cancellationToken);
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        return new AddWatchlistTitleResult(await watchlist.AddAsync(
            account.Id,
            command.TitleId,
            contentType,
            cancellationToken));
    }
}
