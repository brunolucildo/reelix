using Reelix.Application.Authentication;

namespace Reelix.Application.Lists;

/// <summary>
/// <c>POST /title-status</c>: favorite and watchlist state of up to 50 titles. A read: a subject
/// without an account gets every title as neither favorite nor in the watchlist.
/// </summary>
public sealed class GetTitleRelationStatusesUseCase(
    IUserAccountRepository accounts,
    ITitleRelationStatuses statuses)
{
    public async Task<GetTitleRelationStatusesResult> ExecuteAsync(
        GetTitleRelationStatusesQuery query,
        CancellationToken cancellationToken)
    {
        var titleIds = query.TitleIds;
        if (titleIds is null || titleIds.Count > 50 ||
            titleIds.Any(titleId => titleId == Guid.Empty) ||
            titleIds.Distinct().Count() != titleIds.Count)
        {
            throw new ArgumentException("Informe até 50 títulos únicos e válidos.", nameof(query));
        }

        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        return new GetTitleRelationStatusesResult(account is null
            ? titleIds.Select(titleId => new TitleRelationStatus(titleId, false, false)).ToArray()
            : await statuses.GetAsync(account.Id, titleIds, cancellationToken));
    }
}
