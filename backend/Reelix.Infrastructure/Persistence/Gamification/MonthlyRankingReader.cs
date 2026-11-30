using Microsoft.EntityFrameworkCore;
using Reelix.Application.Authentication;
using Reelix.Application.Common;
using Reelix.Application.Gamification;
using Reelix.Application.Social;
using Reelix.Application.Tracking;
using Reelix.Application.Users;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Gamification;

/// <summary>
/// Reads the raw material of the monthly ranking in one consistent snapshot: who takes part (the
/// viewer and the accepted friends who opted in), how many movies each watched in the month and how
/// the scores are distributed. Friends, counts and names come from the ports of Social, Tracking
/// and Users, inside this snapshot. Positions are decided by the use case; candidates are ordered
/// by movies (descending) and account id (PostgreSQL uuid order), after the cursor.
/// </summary>
public sealed class MonthlyRankingReader(
    ReelixDbContext dbContext,
    IFriendDirectory friends,
    IWatchedTitlesReader watched,
    IUserProfileDirectory profiles,
    IInactiveAccountDirectory inactiveAccounts) : IMonthlyRankingReader
{
    public async Task<MonthlyRankingData> GetAsync(
        Guid viewerAccountId,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        GamificationRankingCursor? cursor,
        int limit,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.RepeatableRead,
            cancellationToken);
        var viewerPreferences = await dbContext.GamificationPreferences
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.AccountId == viewerAccountId, cancellationToken);
        if (viewerPreferences?.RankingEnabled != true)
        {
            await transaction.CommitAsync(cancellationToken);
            return MonthlyRankingData.Disabled;
        }

        var acceptedFriendIds = await friends.GetAcceptedFriendIdsAsync(viewerAccountId, cancellationToken);
        var friendIdsToConsider = acceptedFriendIds.Distinct().ToArray();
        var inactiveFriendIds = await inactiveAccounts.GetInactiveAsync(friendIdsToConsider, cancellationToken);
        var participantIds = friendIdsToConsider
            .Where(friendId => !inactiveFriendIds.Contains(friendId))
            .Append(viewerAccountId)
            .Distinct()
            .ToArray();
        var optedInIds = await dbContext.GamificationPreferences
            .Where(preferences =>
                participantIds.Contains(preferences.AccountId) &&
                preferences.RankingEnabled)
            .Select(preferences => preferences.AccountId)
            .ToArrayAsync(cancellationToken);
        var counts = await watched.CountMoviesWatchedAsync(optedInIds, periodStart, periodEnd, cancellationToken);
        var cards = await profiles.GetCardsAsync(counts.Keys.ToArray(), cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var scoreDistribution = counts.Values
            .GroupBy(moviesWatched => moviesWatched)
            .Select(group => new RankingScoreBucket(group.Key, group.Count()))
            .ToArray();
        var page = counts
            .Select(count => new RankingCandidate(
                count.Key,
                DisplayNamePolicy.Shown(cards.GetValueOrDefault(count.Key)?.DisplayName),
                count.Value))
            .Where(item => cursor is null ||
                item.MoviesWatched < cursor.MoviesWatched ||
                (item.MoviesWatched == cursor.MoviesWatched &&
                 TimelinePosition.CompareIds(item.AccountId, cursor.AccountId) > 0))
            .OrderByDescending(item => item.MoviesWatched)
            .ThenBy(item => item.AccountId.ToString(), StringComparer.Ordinal)
            .Take(limit + 1)
            .ToArray();
        return new MonthlyRankingData(true, page, scoreDistribution);
    }
}
