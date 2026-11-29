namespace Reelix.Application.Users;

/// <summary>
/// Narrow port exposed by Users: makes sure the <c>user_preferences</c> row of an account exists.
/// Lists calls it as an explicit write step before adding a favorite, because a favorite title
/// belongs to the preferences row (foreign key). Concurrent calls resolve to one row.
/// </summary>
public interface IUserPreferencesProvisioner
{
    Task EnsureAsync(Guid accountId, CancellationToken cancellationToken);
}
