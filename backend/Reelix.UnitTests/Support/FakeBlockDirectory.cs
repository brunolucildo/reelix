using Reelix.Application.Moderation;

namespace Reelix.UnitTests.Support;

/// <summary>The in-memory <see cref="IBlockDirectory"/> of the unit tests: nobody blocks anybody until a test says so.</summary>
public sealed class FakeBlockDirectory : IBlockDirectory
{
    private readonly HashSet<(Guid, Guid)> _pairs = [];

    /// <summary>The two accounts block each other from now on (the direction does not matter).</summary>
    public FakeBlockDirectory Block(Guid first, Guid second)
    {
        _pairs.Add((first, second));
        _pairs.Add((second, first));
        return this;
    }

    public Task<IReadOnlySet<Guid>> GetBlockedWithAsync(Guid accountId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<Guid>>(_pairs.Where(pair => pair.Item1 == accountId).Select(pair => pair.Item2).ToHashSet());
}
