using Reelix.Application.Authentication;

namespace Reelix.E2EHost;

/// <summary>
/// Stands in for Supabase's admin API in the E2E host: the suite never reaches Supabase, so removing
/// the identity of a deleted account does nothing (spec 0027).
/// </summary>
public sealed class LocalIdentityAccountRemover : IIdentityAccountRemover
{
    public Task RemoveAsync(Guid supabaseUserId, CancellationToken cancellationToken) => Task.CompletedTask;
}
