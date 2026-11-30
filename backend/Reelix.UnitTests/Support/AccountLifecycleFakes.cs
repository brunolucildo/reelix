using Reelix.Application.Authentication;

namespace Reelix.UnitTests.Support;

/// <summary>Records what the lifecycle flows did, in order, so tests can assert the sequence (spec 0027).</summary>
public sealed class LifecycleLog
{
    private readonly List<string> _events = [];

    public IReadOnlyList<string> Events => _events;

    public void Add(string entry) => _events.Add(entry);
}

public sealed class FakeAccountDataContributor(
    string section,
    LifecycleLog log,
    int order = 0,
    object? data = null,
    Func<Guid, Exception?>? failOnErase = null) : IAccountDataContributor
{
    public string Section => section;

    public int Order => order;

    public Task<object> ExportAsync(Guid accountId, CancellationToken cancellationToken) =>
        Task.FromResult(data ?? new { accountId });

    public Task EraseAsync(Guid accountId, CancellationToken cancellationToken)
    {
        if (failOnErase?.Invoke(accountId) is { } failure)
        {
            throw failure;
        }

        log.Add($"erase:{section}");
        return Task.CompletedTask;
    }
}

public sealed class FakeIdentityAccountRemover(LifecycleLog log, Func<Guid, Exception?>? failFor = null) : IIdentityAccountRemover
{
    public List<Guid> Removed { get; } = [];

    public Task RemoveAsync(Guid supabaseUserId, CancellationToken cancellationToken)
    {
        if (failFor?.Invoke(supabaseUserId) is { } failure)
        {
            throw failure;
        }

        Removed.Add(supabaseUserId);
        log.Add("remove-identity");
        return Task.CompletedTask;
    }
}

public sealed class FakeAccountErasureTransaction(LifecycleLog log) : IAccountErasureTransaction
{
    public async Task ExecuteAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken)
    {
        log.Add("begin");
        await work(cancellationToken);
        log.Add("commit");
    }
}
