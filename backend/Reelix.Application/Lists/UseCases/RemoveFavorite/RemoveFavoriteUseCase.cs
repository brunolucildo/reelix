using Reelix.Application.Authentication;

namespace Reelix.Application.Lists;

/// <summary><c>DELETE /favorites/{titleId}</c>: removes the favorite (idempotent).</summary>
public sealed class RemoveFavoriteUseCase(
    IUserAccountRepository accounts,
    IFavoriteTitles favorites)
{
    public async Task<RemoveFavoriteResult> ExecuteAsync(
        RemoveFavoriteCommand command,
        CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        await favorites.RemoveAsync(account.Id, command.TitleId, cancellationToken);
        return new RemoveFavoriteResult();
    }
}
