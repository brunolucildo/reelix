using Reelix.Domain.Users;

namespace Reelix.Application.Authentication;

/// <summary>
/// Port for the internal account that belongs to a Supabase identity. Reading and provisioning
/// are separate, explicit steps: <see cref="FindAsync"/> never writes, <see cref="EnsureAsync"/>
/// creates the account when it is missing.
/// </summary>
public interface IUserAccountRepository
{
    /// <summary>Returns the account of the Supabase user, or null when it does not exist yet.</summary>
    Task<UserAccount?> FindAsync(
        Guid supabaseUserId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Returns the account of the Supabase user, creating it when missing. Concurrent calls for
    /// the same user resolve to a single row (unique index on the Supabase user id).
    /// </summary>
    Task<UserAccount> EnsureAsync(
        Guid supabaseUserId,
        CancellationToken cancellationToken);

    /// <summary>The account with this internal id, or null.</summary>
    Task<UserAccount?> FindByIdAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>Accounts whose scheduled deletion is due at <paramref name="now"/> and not yet purged, oldest first.</summary>
    Task<IReadOnlyList<UserAccount>> GetDueForPurgeAsync(
        DateTimeOffset now,
        int limit,
        CancellationToken cancellationToken);

    /// <summary>Persists the changes made to a loaded account.</summary>
    Task SaveAsync(UserAccount account, CancellationToken cancellationToken);
}
