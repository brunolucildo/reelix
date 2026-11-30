using System.Collections.Concurrent;
using Reelix.Application.Authentication;
using Reelix.Domain.Users;
using Reelix.UnitTests.Common;

namespace Reelix.UnitTests.Support;

/// <summary>
/// The only in-memory <see cref="IUserAccountRepository"/> of the test suite (spec 0021, R7).
/// <see cref="EverySubjectHasAnAccount"/> models a signed-in user whose account already exists
/// (reads see it); <see cref="Empty"/> models a new user, so reads see nothing until a test
/// adds the account or a flow ensures it. Every call is recorded in <see cref="Calls"/>.
/// </summary>
public sealed class FakeUserAccountRepository : IUserAccountRepository
{
    private readonly ConcurrentDictionary<Guid, UserAccount> _accounts = new();
    private readonly ConcurrentQueue<string> _calls = new();
    private readonly bool _readsFindEveryone;

    /// <summary>When set, a call for any other subject fails (the flow used the wrong identity).</summary>
    private readonly Guid? _onlySubject;

    /// <summary>When set, every call throws it: proves a flow got past validation to the account step.</summary>
    private readonly Func<Exception>? _failure;

    private FakeUserAccountRepository(bool readsFindEveryone, Guid? onlySubject, Func<Exception>? failure)
    {
        _readsFindEveryone = readsFindEveryone;
        _onlySubject = onlySubject;
        _failure = failure;
    }

    /// <summary>Every subject already has an account: <see cref="FindAsync"/> answers like <see cref="EnsureAsync"/>.</summary>
    public static FakeUserAccountRepository EverySubjectHasAnAccount(
        Guid? onlySubject = null,
        Func<Exception>? failure = null) =>
        new(readsFindEveryone: true, onlySubject, failure);

    /// <summary>Only <paramref name="account"/> is signed in; a call for another subject fails.</summary>
    public static FakeUserAccountRepository SignedIn(UserAccount account) =>
        EverySubjectHasAnAccount(account.SupabaseUserId).WithAccount(account);

    /// <summary>No account exists until the test adds one or a flow ensures it.</summary>
    public static FakeUserAccountRepository Empty() => new(readsFindEveryone: false, null, null);

    /// <summary>"find" and "ensure", in call order.</summary>
    public IReadOnlyList<string> Calls => [.. _calls];

    public void ClearCalls() => _calls.Clear();

    public FakeUserAccountRepository WithAccount(Guid supabaseUserId)
    {
        AccountOf(supabaseUserId);
        return this;
    }

    public FakeUserAccountRepository WithAccount(UserAccount account)
    {
        _accounts[account.SupabaseUserId!.Value] = account;
        return this;
    }

    /// <summary>The account of the subject, created (without recording a call) when missing.</summary>
    public UserAccount AccountOf(Guid supabaseUserId) =>
        _accounts.GetOrAdd(supabaseUserId, id => UserAccount.Create(id, FixedTimeProvider.DefaultNow));

    public Guid GetAccountId(Guid supabaseUserId) => AccountOf(supabaseUserId).Id;

    public Task<UserAccount?> FindAsync(Guid supabaseUserId, CancellationToken cancellationToken)
    {
        Record("find", supabaseUserId);
        if (_readsFindEveryone)
        {
            return Task.FromResult<UserAccount?>(AccountOf(supabaseUserId));
        }

        _accounts.TryGetValue(supabaseUserId, out var account);
        return Task.FromResult(account);
    }

    public Task<UserAccount> EnsureAsync(Guid supabaseUserId, CancellationToken cancellationToken)
    {
        Record("ensure", supabaseUserId);
        return Task.FromResult(AccountOf(supabaseUserId));
    }

    public Task<UserAccount?> FindByIdAsync(Guid accountId, CancellationToken cancellationToken) =>
        Task.FromResult(_accounts.Values.SingleOrDefault(account => account.Id == accountId));

    public Task<IReadOnlyList<UserAccount>> GetDueForPurgeAsync(
        DateTimeOffset now,
        int limit,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<UserAccount>>(_accounts.Values
            .Where(account => account.IsDueForPurge(now))
            .OrderBy(account => account.DeletionScheduledFor)
            .Take(limit)
            .ToArray());

    /// <summary>The accounts saved through <see cref="SaveAsync"/>, in call order.</summary>
    public IReadOnlyList<UserAccount> Saved => [.. _saved];

    private readonly ConcurrentQueue<UserAccount> _saved = new();

    public Task SaveAsync(UserAccount account, CancellationToken cancellationToken)
    {
        _saved.Enqueue(account);
        return Task.CompletedTask;
    }

    private void Record(string call, Guid supabaseUserId)
    {
        _calls.Enqueue(call);
        if (_failure is not null)
        {
            throw _failure();
        }

        if (_onlySubject is { } expected && expected != supabaseUserId)
        {
            throw new InvalidOperationException("Unexpected authenticated subject.");
        }
    }
}
