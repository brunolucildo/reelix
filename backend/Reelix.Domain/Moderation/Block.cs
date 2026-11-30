namespace Reelix.Domain.Moderation;

/// <summary>
/// One person blocking another (spec 0030). The effect is mutual: neither sees the other's content,
/// profile, requests or activity.
/// </summary>
public sealed class Block
{
    private Block()
    {
    }

    private Block(Guid id, Guid blockerAccountId, Guid blockedAccountId, DateTimeOffset createdAt)
    {
        Id = id;
        BlockerAccountId = blockerAccountId;
        BlockedAccountId = blockedAccountId;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid BlockerAccountId { get; private set; }

    public Guid BlockedAccountId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Block Create(Guid blockerAccountId, Guid blockedAccountId, DateTimeOffset now)
    {
        if (blockerAccountId == Guid.Empty || blockedAccountId == Guid.Empty)
        {
            throw new ArgumentException("A block needs two accounts.");
        }

        if (blockerAccountId == blockedAccountId)
        {
            throw new ArgumentException("Nobody blocks themselves.");
        }

        return new Block(Guid.NewGuid(), blockerAccountId, blockedAccountId, now);
    }
}
