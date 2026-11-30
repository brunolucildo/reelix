namespace Reelix.Domain.Users;

public sealed class UserAccount
{
    /// <summary>How long a requested deletion can be cancelled before it becomes definitive.</summary>
    public static readonly TimeSpan DeletionGracePeriod = TimeSpan.FromDays(14);

    // For EF Core: the Supabase link is nullable, so the constructor below cannot be bound to the column.
    private UserAccount()
    {
    }

    private UserAccount(Guid id, Guid supabaseUserId, DateTimeOffset createdAt)
    {
        Id = id;
        SupabaseUserId = supabaseUserId;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    /// <summary>The Supabase identity; null once the account was purged (it keeps no link to a person).</summary>
    public Guid? SupabaseUserId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>When the owner asked to delete the account; null when no deletion is pending.</summary>
    public DateTimeOffset? DeletionRequestedAt { get; private set; }

    /// <summary>When the deletion becomes definitive; the account is deactivated until then.</summary>
    public DateTimeOffset? DeletionScheduledFor { get; private set; }

    /// <summary>When the personal data was erased; the row stays as an anonymous tombstone.</summary>
    public DateTimeOffset? PurgedAt { get; private set; }

    /// <summary>A pending or completed deletion: the account is invisible to others and unusable by its owner.</summary>
    public bool IsDeactivated => DeletionScheduledFor.HasValue || PurgedAt.HasValue;

    public bool IsPurged => PurgedAt.HasValue;

    public static UserAccount Create(Guid supabaseUserId, DateTimeOffset now)
    {
        if (supabaseUserId == Guid.Empty)
        {
            throw new ArgumentException("Informe um identificador de usuário Supabase válido.", nameof(supabaseUserId));
        }

        return new UserAccount(Guid.NewGuid(), supabaseUserId, now);
    }

    /// <summary>
    /// Schedules the deletion <see cref="DeletionGracePeriod"/> after <paramref name="now"/>. Asking
    /// again keeps the first date, so repeating the request never postpones it.
    /// </summary>
    public void ScheduleDeletion(DateTimeOffset now)
    {
        EnsureNotPurged();
        if (DeletionScheduledFor.HasValue)
        {
            return;
        }

        DeletionRequestedAt = now;
        DeletionScheduledFor = now + DeletionGracePeriod;
    }

    /// <summary>Cancels a pending deletion; without one it does nothing.</summary>
    public void CancelDeletion()
    {
        EnsureNotPurged();
        DeletionRequestedAt = null;
        DeletionScheduledFor = null;
    }

    public bool IsDueForPurge(DateTimeOffset now) =>
        !PurgedAt.HasValue && DeletionScheduledFor.HasValue && DeletionScheduledFor.Value <= now;

    /// <summary>Turns the account into an anonymous tombstone: the Supabase link is cut.</summary>
    public void Purge(DateTimeOffset now)
    {
        if (PurgedAt.HasValue)
        {
            return;
        }

        if (!DeletionScheduledFor.HasValue)
        {
            throw new InvalidOperationException("Só uma conta com exclusão agendada pode ser apagada.");
        }

        PurgedAt = now;
        SupabaseUserId = null;
    }

    private void EnsureNotPurged()
    {
        if (PurgedAt.HasValue)
        {
            throw new InvalidOperationException("A conta já foi apagada.");
        }
    }
}
