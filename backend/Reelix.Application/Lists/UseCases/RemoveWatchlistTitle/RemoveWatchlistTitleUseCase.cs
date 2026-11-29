using Reelix.Application.Authentication;

namespace Reelix.Application.Lists;

/// <summary><c>DELETE /watchlist/{titleId}</c>: removes the title from the watchlist (idempotent).</summary>
public sealed class RemoveWatchlistTitleUseCase(
    IUserAccountRepository accounts,
    IWatchlistTitles watchlist)
{
    public async Task<RemoveWatchlistTitleResult> ExecuteAsync(
        RemoveWatchlistTitleCommand command,
        CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        await watchlist.RemoveAsync(account.Id, command.TitleId, cancellationToken);
        return new RemoveWatchlistTitleResult();
    }
}
