using Microsoft.EntityFrameworkCore;
using Npgsql;
using Reelix.Application.Social;
using Reelix.Domain.Social;

namespace Reelix.Infrastructure.Persistence.Social;

/// <summary>
/// Persists relationships and their social events, and reads relationships. It knows the database
/// errors (unique index, concurrency) and reports them as conflicts; it decides no rule.
/// </summary>
public sealed class FriendRelationshipStore(ReelixDbContext dbContext)
    : IFriendRelationshipStore, IFriendRelationshipReader
{
    public Task<FriendRelationship?> FindAsync(Guid relationshipId, CancellationToken cancellationToken) =>
        dbContext.FriendRelationships.SingleOrDefaultAsync(
            relationship => relationship.Id == relationshipId,
            cancellationToken);

    public Task<FriendRelationship?> FindBetweenAsync(
        Guid firstAccountId,
        Guid secondAccountId,
        CancellationToken cancellationToken)
    {
        var (first, second) = firstAccountId.CompareTo(secondAccountId) < 0
            ? (firstAccountId, secondAccountId)
            : (secondAccountId, firstAccountId);
        return dbContext.FriendRelationships.SingleOrDefaultAsync(
            relationship => relationship.FirstAccountId == first && relationship.SecondAccountId == second,
            cancellationToken);
    }

    public async Task SaveRequestAsync(
        FriendRelationship relationship,
        bool isNew,
        SocialEvent requested,
        CancellationToken cancellationToken)
    {
        if (isNew)
        {
            dbContext.FriendRelationships.Add(relationship);
        }

        dbContext.SocialEvents.Add(requested);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
            })
        {
            throw new FriendshipConflictException(
                "Já existe uma solicitação ou amizade entre essas contas.",
                exception);
        }
    }

    public async Task SaveTransitionAsync(
        FriendRelationship relationship,
        SocialEvent? socialEvent,
        CancellationToken cancellationToken)
    {
        dbContext.FriendRelationships.Update(relationship);
        if (socialEvent is not null)
        {
            dbContext.SocialEvents.Add(socialEvent);
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new FriendshipConflictException(
                "A relação foi alterada por outra solicitação. Atualize os dados e tente novamente.",
                exception);
        }
    }

    public async Task<IReadOnlyDictionary<Guid, RelationshipView>> GetWithAsync(
        Guid accountId,
        IReadOnlyCollection<Guid> otherAccountIds,
        CancellationToken cancellationToken)
    {
        var others = otherAccountIds.Distinct().ToArray();
        var relationships = await dbContext.FriendRelationships
            .AsNoTracking()
            .Where(relationship =>
                (relationship.FirstAccountId == accountId && others.Contains(relationship.SecondAccountId)) ||
                (relationship.SecondAccountId == accountId && others.Contains(relationship.FirstAccountId)))
            .ToArrayAsync(cancellationToken);
        return relationships.ToDictionary(
            relationship => relationship.OtherAccount(accountId),
            relationship => View(relationship, accountId));
    }

    public async Task<IReadOnlyList<RelationshipView>> GetFriendsPageAsync(
        Guid accountId,
        SocialCursor? cursor,
        int limit,
        CancellationToken cancellationToken)
    {
        var relationships = await dbContext.FriendRelationships
            .AsNoTracking()
            .Where(relationship =>
                relationship.Status == FriendRelationshipStatus.Accepted &&
                (relationship.FirstAccountId == accountId || relationship.SecondAccountId == accountId) &&
                (cursor == null ||
                 relationship.UpdatedAt < cursor.OccurredAt ||
                 (relationship.UpdatedAt == cursor.OccurredAt &&
                  relationship.Id.CompareTo(cursor.Id) < 0)))
            .OrderByDescending(relationship => relationship.UpdatedAt)
            .ThenByDescending(relationship => relationship.Id)
            .Take(limit)
            .ToArrayAsync(cancellationToken);
        return relationships.Select(relationship => View(relationship, accountId)).ToArray();
    }

    public async Task<IReadOnlyList<RelationshipView>> GetRequestsPageAsync(
        Guid accountId,
        bool incoming,
        SocialCursor? cursor,
        int limit,
        CancellationToken cancellationToken)
    {
        var requests = await dbContext.FriendRelationships
            .AsNoTracking()
            .Where(relationship =>
                relationship.Status == FriendRelationshipStatus.Pending &&
                (incoming
                    ? relationship.AddresseeAccountId == accountId
                    : relationship.RequesterAccountId == accountId) &&
                (cursor == null ||
                 relationship.CreatedAt < cursor.OccurredAt ||
                 (relationship.CreatedAt == cursor.OccurredAt &&
                  relationship.Id.CompareTo(cursor.Id) < 0)))
            .OrderByDescending(relationship => relationship.CreatedAt)
            .ThenByDescending(relationship => relationship.Id)
            .Take(limit)
            .ToArrayAsync(cancellationToken);
        return requests.Select(relationship => View(relationship, accountId)).ToArray();
    }

    private static RelationshipView View(FriendRelationship relationship, Guid accountId) =>
        new(
            relationship.Id,
            relationship.OtherAccount(accountId),
            relationship.Status,
            relationship.RequesterAccountId,
            relationship.CreatedAt,
            relationship.UpdatedAt);
}
