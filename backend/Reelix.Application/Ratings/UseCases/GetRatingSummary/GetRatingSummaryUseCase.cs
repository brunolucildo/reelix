using Reelix.Application.Authentication;

namespace Reelix.Application.Ratings;

/// <summary>
/// <c>GET /ratings/{type}/{id}</c>: public average and count of a catalog target plus the caller's
/// own rating. It never writes: without an account there is no own rating.
/// </summary>
public sealed class GetRatingSummaryUseCase(
    IUserAccountRepository accounts,
    ReviewTargets targets,
    IRatingStore ratings)
{
    public async Task<GetRatingSummaryResult> ExecuteAsync(
        GetRatingSummaryQuery query,
        CancellationToken cancellationToken)
    {
        await targets.ValidateAsync(query.TargetId, query.TargetType, query.SeriesId, cancellationToken);
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        var statistics = await ratings.GetStatisticsAsync(
            account?.Id ?? Guid.Empty,
            query.TargetId,
            query.TargetType.ToDomain(),
            cancellationToken);
        return new GetRatingSummaryResult(statistics.ToSummary(query.TargetId, query.TargetType));
    }
}
