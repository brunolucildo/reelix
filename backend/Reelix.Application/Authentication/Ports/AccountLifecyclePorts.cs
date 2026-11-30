namespace Reelix.Application.Authentication;

/// <summary>
/// What each module contributes to the lifecycle of an account (spec 0027): its own data for the
/// export and the erasure of its own data. Authentication orchestrates; every module implements this
/// contract for the tables it owns, so no module reads another module's tables.
/// </summary>
public interface IAccountDataContributor
{
    /// <summary>The key of the module's section in the export (camelCase).</summary>
    string Section { get; }

    /// <summary>
    /// Runs erasures in ascending order. Notifications comes before Social because it reads the social
    /// events outbox to find the notifications that speak about the account (ADR 0007).
    /// </summary>
    int Order => 0;

    /// <summary>The module's data of the account, shaped for the JSON export.</summary>
    Task<object> ExportAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>Erases the personal data of the account in the module's tables (idempotent).</summary>
    Task EraseAsync(Guid accountId, CancellationToken cancellationToken);
}

/// <summary>
/// Port exposed by Authentication to the other modules: which of the given accounts are deactivated
/// (deletion scheduled or already purged) and must disappear for everybody else.
/// </summary>
public interface IInactiveAccountDirectory
{
    Task<IReadOnlySet<Guid>> GetInactiveAsync(
        IReadOnlyCollection<Guid> accountIds,
        CancellationToken cancellationToken);
}

/// <summary>Removes the identity of an account from the identity provider (Supabase Auth).</summary>
public interface IIdentityAccountRemover
{
    /// <summary>Removes the user; a user that no longer exists counts as removed.</summary>
    Task RemoveAsync(Guid supabaseUserId, CancellationToken cancellationToken);
}

/// <summary>Runs the erasure of every module and the tombstone as one atomic unit.</summary>
public interface IAccountErasureTransaction
{
    Task ExecuteAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken);
}
