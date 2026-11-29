using Reelix.Application.Authentication;

namespace Reelix.Application.Lists;

/// <summary>
/// <c>PUT /lists/{listId}/titles/order</c>: sets the order of every title of a private list; the
/// ids must be exactly the titles the list has now.
/// </summary>
public sealed class ReorderCustomListTitlesUseCase(
    IUserAccountRepository accounts,
    ICustomListTitles listTitles)
{
    public async Task<ReorderCustomListTitlesResult> ExecuteAsync(
        ReorderCustomListTitlesCommand command,
        CancellationToken cancellationToken)
    {
        var titleIds = command.TitleIds;
        if (titleIds is null || titleIds.Any(titleId => titleId == Guid.Empty) ||
            titleIds.Distinct().Count() != titleIds.Count)
        {
            throw new ArgumentException("A ordenação deve conter títulos únicos e válidos.", nameof(command));
        }

        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        return new ReorderCustomListTitlesResult(await listTitles.ReorderAsync(
            account.Id,
            command.ListId,
            titleIds,
            cancellationToken));
    }
}
