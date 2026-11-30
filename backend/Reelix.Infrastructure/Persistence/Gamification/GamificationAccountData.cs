using Microsoft.EntityFrameworkCore;
using Reelix.Application.Authentication;

namespace Reelix.Infrastructure.Persistence.Gamification;

/// <summary>Gamification's share of the account export and erasure: achievements and preferences (spec 0027).</summary>
public sealed class GamificationAccountData(ReelixDbContext dbContext) : IAccountDataContributor
{
    public string Section => "gamification";

    public async Task<object> ExportAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var achievements = await dbContext.UserAchievements.AsNoTracking()
            .Where(item => item.AccountId == accountId)
            .Join(
                dbContext.AchievementDefinitions,
                item => item.DefinitionId,
                definition => definition.Id,
                (item, definition) => new
                {
                    definition.Code,
                    definition.Title,
                    Status = item.Status.ToString(),
                    item.FirstEarnedAt,
                    item.LastEarnedAt,
                })
            .OrderBy(item => item.FirstEarnedAt).ThenBy(item => item.Code)
            .ToArrayAsync(cancellationToken);
        var preferences = await dbContext.GamificationPreferences.AsNoTracking()
            .Where(item => item.AccountId == accountId)
            .Select(item => new { item.BadgesPublic, item.RankingEnabled, item.UpdatedAt })
            .SingleOrDefaultAsync(cancellationToken);
        return new { achievements, preferences };
    }

    public async Task EraseAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await dbContext.UserAchievements.Where(item => item.AccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.GamificationPreferences.Where(item => item.AccountId == accountId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
