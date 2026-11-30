using Reelix.Application.Authentication;
using Reelix.Domain.Users;
using Reelix.UnitTests.Common;
using Reelix.UnitTests.Support;

namespace Reelix.UnitTests.Account;

/// <summary>The definitive deletion of spec 0027 (R8 to R11), one cycle at a time, with fakes.</summary>
public sealed class PurgeDeletedAccountsUseCaseTests
{
    private readonly FixedTimeProvider _clock = FixedTimeProvider.AtDefault();
    private readonly LifecycleLog _log = new();

    private (FakeUserAccountRepository Accounts, UserAccount Account) AccountScheduled(Guid? subject = null)
    {
        var accounts = FakeUserAccountRepository.EverySubjectHasAnAccount();
        var account = accounts.AccountOf(subject ?? Guid.NewGuid());
        account.ScheduleDeletion(_clock.GetUtcNow());
        return (accounts, account);
    }

    private PurgeDeletedAccountsUseCase UseCase(
        FakeUserAccountRepository accounts,
        FakeIdentityAccountRemover remover,
        params FakeAccountDataContributor[] contributors) =>
        new(accounts, contributors, remover, new FakeAccountErasureTransaction(_log), _clock);

    [Fact]
    public async Task BeforeTheDeadline_NothingIsTouched()
    {
        var (accounts, account) = AccountScheduled();
        var remover = new FakeIdentityAccountRemover(_log);
        _clock.Advance(TimeSpan.FromDays(14) - TimeSpan.FromTicks(1));

        var result = await UseCase(accounts, remover, new FakeAccountDataContributor("users", _log))
            .ExecuteAsync(CancellationToken.None);

        Assert.Equal(0, result.Purged);
        Assert.Empty(_log.Events);
        Assert.False(account.IsPurged);
        Assert.NotNull(account.SupabaseUserId);
    }

    [Fact]
    public async Task AfterTheDeadline_RemovesTheIdentityFirst_ThenErasesEveryModuleInOrderAndLeavesATombstone()
    {
        var subject = Guid.NewGuid();
        var (accounts, account) = AccountScheduled(subject);
        var remover = new FakeIdentityAccountRemover(_log);
        _clock.Advance(TimeSpan.FromDays(14));

        var result = await UseCase(
            accounts,
            remover,
            new FakeAccountDataContributor("social", _log, order: 100),
            new FakeAccountDataContributor("notifications", _log),
            new FakeAccountDataContributor("users", _log)).ExecuteAsync(CancellationToken.None);

        Assert.Equal(1, result.Purged);
        Assert.Empty(result.Failures);
        Assert.Equal(
            ["remove-identity", "begin", "erase:notifications", "erase:users", "erase:social", "commit"],
            _log.Events);
        Assert.Equal([subject], remover.Removed);
        Assert.True(account.IsPurged);
        Assert.Null(account.SupabaseUserId);
        Assert.Same(account, Assert.Single(accounts.Saved));
    }

    [Fact]
    public async Task WhenTheIdentityProviderFails_TheAccountStaysPendingAndTheNextOneIsStillPurged()
    {
        var accounts = FakeUserAccountRepository.EverySubjectHasAnAccount();
        var failing = accounts.AccountOf(Guid.NewGuid());
        var healthy = accounts.AccountOf(Guid.NewGuid());
        failing.ScheduleDeletion(_clock.GetUtcNow().AddHours(-1));
        healthy.ScheduleDeletion(_clock.GetUtcNow());
        _clock.Advance(TimeSpan.FromDays(15));
        var remover = new FakeIdentityAccountRemover(
            _log,
            failFor: id => id == failing.SupabaseUserId ? new InvalidOperationException("supabase down") : null);

        var result = await UseCase(accounts, remover, new FakeAccountDataContributor("users", _log))
            .ExecuteAsync(CancellationToken.None);

        Assert.Equal(1, result.Purged);
        var failure = Assert.Single(result.Failures);
        Assert.Equal(failing.Id, failure.AccountId);
        Assert.False(failing.IsPurged);
        Assert.NotNull(failing.SupabaseUserId);
        Assert.True(healthy.IsPurged);
    }

    [Fact]
    public async Task WhenAModuleFailsToErase_TheAccountIsNotMarkedAsPurged()
    {
        var (accounts, account) = AccountScheduled();
        _clock.Advance(TimeSpan.FromDays(14));
        var remover = new FakeIdentityAccountRemover(_log);

        var result = await UseCase(
            accounts,
            remover,
            new FakeAccountDataContributor("lists", _log, failOnErase: _ => new InvalidOperationException("db"))).ExecuteAsync(CancellationToken.None);

        Assert.Equal(0, result.Purged);
        Assert.Single(result.Failures);
        Assert.False(account.IsPurged);
        Assert.Empty(accounts.Saved);
        Assert.DoesNotContain("commit", _log.Events);
    }

    [Fact]
    public async Task ARetryAfterAFailureFinishesTheJob_BecauseEveryStepIsIdempotent()
    {
        var (accounts, account) = AccountScheduled();
        _clock.Advance(TimeSpan.FromDays(14));
        var remover = new FakeIdentityAccountRemover(_log);
        var failNext = true;
        var contributor = new FakeAccountDataContributor(
            "lists",
            _log,
            failOnErase: _ =>
            {
                var fail = failNext;
                failNext = false;
                return fail ? new InvalidOperationException("db") : null;
            });
        var useCase = UseCase(accounts, remover, contributor);

        var first = await useCase.ExecuteAsync(CancellationToken.None);
        var second = await useCase.ExecuteAsync(CancellationToken.None);

        Assert.Equal(0, first.Purged);
        Assert.Equal(1, second.Purged);
        Assert.True(account.IsPurged);
    }

    [Fact]
    public async Task APurgedAccountIsNotPurgedAgain()
    {
        var (accounts, _) = AccountScheduled();
        _clock.Advance(TimeSpan.FromDays(14));
        var useCase = UseCase(accounts, new FakeIdentityAccountRemover(_log), new FakeAccountDataContributor("users", _log));

        await useCase.ExecuteAsync(CancellationToken.None);
        _log.Events.ToList();
        var second = await useCase.ExecuteAsync(CancellationToken.None);

        Assert.Equal(0, second.Purged);
        Assert.Single(_log.Events, entry => entry == "remove-identity");
    }

    [Fact]
    public async Task Cancellation_StopsTheCycleInsteadOfBecomingAFailure()
    {
        var (accounts, _) = AccountScheduled();
        _clock.Advance(TimeSpan.FromDays(14));
        using var cancellation = new CancellationTokenSource();
        var remover = new FakeIdentityAccountRemover(_log, failFor: _ =>
        {
            cancellation.Cancel();
            return new OperationCanceledException(cancellation.Token);
        });

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            UseCase(accounts, remover).ExecuteAsync(cancellation.Token));
    }
}
