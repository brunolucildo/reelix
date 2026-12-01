using Microsoft.EntityFrameworkCore;
using Npgsql;
using Reelix.Application.Moderation;
using Reelix.Domain.Moderation;

namespace Reelix.Infrastructure.Persistence.Moderation;

/// <summary>Blocks of the Moderation module and the directory the other modules read (spec 0030).</summary>
public sealed class BlockStore(ReelixDbContext dbContext) : IBlockStore, IBlockDirectory
{
    public async Task<bool> AddIfMissingAsync(Block block, CancellationToken cancellationToken)
    {
        var exists = await dbContext.Blocks.AnyAsync(
            item => item.BlockerAccountId == block.BlockerAccountId && item.BlockedAccountId == block.BlockedAccountId,
            cancellationToken);
        if (exists)
        {
            return false;
        }

        dbContext.Blocks.Add(block);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A concurrent request blocked first: the pair is blocked, which is the result asked for.
            dbContext.Entry(block).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> RemoveAsync(Guid blockerAccountId, Guid blockedAccountId, CancellationToken cancellationToken) =>
        await dbContext.Blocks
            .Where(item => item.BlockerAccountId == blockerAccountId && item.BlockedAccountId == blockedAccountId)
            .ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<BlockPage> ListByBlockerAsync(
        Guid blockerAccountId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Blocks.AsNoTracking()
            .Where(item => item.BlockerAccountId == blockerAccountId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(item => item.CreatedAt).ThenBy(item => item.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(cancellationToken);
        return new BlockPage(items, total);
    }

    public async Task<IReadOnlySet<Guid>> GetBlockedWithAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var related = await dbContext.Blocks.AsNoTracking()
            .Where(item => item.BlockerAccountId == accountId || item.BlockedAccountId == accountId)
            .Select(item => item.BlockerAccountId == accountId ? item.BlockedAccountId : item.BlockerAccountId)
            .ToArrayAsync(cancellationToken);
        return related.ToHashSet();
    }
}
