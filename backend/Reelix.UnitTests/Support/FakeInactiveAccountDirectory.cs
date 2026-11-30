using Reelix.Application.Authentication;

namespace Reelix.UnitTests.Support;

/// <summary>
/// The in-memory <see cref="IInactiveAccountDirectory"/> of the test suite (spec 0027): every account is
/// active unless a test marks it as deactivated.
/// </summary>
public sealed class FakeInactiveAccountDirectory : IInactiveAccountDirectory
{
    private readonly HashSet<Guid> _inactive = [];

    /// <summary>Nobody is deactivated.</summary>
    public static FakeInactiveAccountDirectory None() => new();

    public FakeInactiveAccountDirectory With(params Guid[] accountIds)
    {
        foreach (var accountId in accountIds)
        {
            _inactive.Add(accountId);
        }

        return this;
    }

    public Task<IReadOnlySet<Guid>> GetInactiveAsync(
        IReadOnlyCollection<Guid> accountIds,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<Guid>>(accountIds.Where(_inactive.Contains).ToHashSet());
}
