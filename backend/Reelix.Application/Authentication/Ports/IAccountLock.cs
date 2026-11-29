namespace Reelix.Application.Authentication;

/// <summary>
/// Port exposed by Authentication: serializes the writes of one account inside the caller's open
/// transaction by locking its <c>user_accounts</c> row (<c>SELECT … FOR UPDATE</c>).
/// </summary>
public interface IAccountLock
{
    /// <summary>Locks the account row until the transaction ends; false when the account does not exist.</summary>
    Task<bool> TryLockAsync(Guid accountId, CancellationToken cancellationToken);
}
