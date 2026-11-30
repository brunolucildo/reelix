using Reelix.Application.Authentication;
using Reelix.Application.Errors;
using Reelix.Domain.Users;
using Reelix.UnitTests.Common;
using Reelix.UnitTests.Support;

namespace Reelix.UnitTests.Account;

/// <summary>The account lifecycle flows of spec 0027 (R1 to R3, R5, R6), with in-memory fakes.</summary>
public sealed class AccountLifecycleUseCaseTests
{
    private static readonly Guid Subject = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public async Task RequestDeletion_WithASignInFromTheLastMinutes_SchedulesFourteenDaysAhead()
    {
        var clock = FixedTimeProvider.AtDefault();
        var accounts = FakeUserAccountRepository.EverySubjectHasAnAccount();
        var useCase = new RequestAccountDeletionUseCase(accounts, clock);

        var result = await useCase.ExecuteAsync(
            new RequestAccountDeletionCommand(Subject, clock.GetUtcNow().AddMinutes(-4)),
            CancellationToken.None);

        Assert.Equal(clock.GetUtcNow().AddDays(14), result.ScheduledFor);
        var account = accounts.AccountOf(Subject);
        Assert.True(account.IsDeactivated);
        Assert.Same(account, Assert.Single(accounts.Saved));
    }

    [Theory]
    [InlineData(-6)]
    [InlineData(-600)]
    public async Task RequestDeletion_WithAnOldSignIn_AsksToConfirmThePasswordAndSchedulesNothing(int minutes)
    {
        var clock = FixedTimeProvider.AtDefault();
        var accounts = FakeUserAccountRepository.EverySubjectHasAnAccount();
        var useCase = new RequestAccountDeletionUseCase(accounts, clock);

        await Assert.ThrowsAsync<RecentLoginRequiredError>(() => useCase.ExecuteAsync(
            new RequestAccountDeletionCommand(Subject, clock.GetUtcNow().AddMinutes(minutes)),
            CancellationToken.None));

        Assert.False(accounts.AccountOf(Subject).IsDeactivated);
        Assert.Empty(accounts.Saved);
    }

    [Fact]
    public async Task RequestDeletion_WithoutOrWithAFutureIssueTime_IsRefused()
    {
        var clock = FixedTimeProvider.AtDefault();
        var accounts = FakeUserAccountRepository.EverySubjectHasAnAccount();
        var useCase = new RequestAccountDeletionUseCase(accounts, clock);

        await Assert.ThrowsAsync<RecentLoginRequiredError>(() =>
            useCase.ExecuteAsync(new RequestAccountDeletionCommand(Subject, null), CancellationToken.None));
        await Assert.ThrowsAsync<RecentLoginRequiredError>(() => useCase.ExecuteAsync(
            new RequestAccountDeletionCommand(Subject, clock.GetUtcNow().AddMinutes(30)),
            CancellationToken.None));
        Assert.Empty(accounts.Saved);
    }

    [Fact]
    public async Task RequestDeletion_AskingAgainKeepsTheFirstDate()
    {
        var clock = FixedTimeProvider.AtDefault();
        var accounts = FakeUserAccountRepository.EverySubjectHasAnAccount();
        var useCase = new RequestAccountDeletionUseCase(accounts, clock);
        var first = await useCase.ExecuteAsync(
            new RequestAccountDeletionCommand(Subject, clock.GetUtcNow()),
            CancellationToken.None);

        clock.Advance(TimeSpan.FromDays(2));
        var second = await useCase.ExecuteAsync(
            new RequestAccountDeletionCommand(Subject, clock.GetUtcNow()),
            CancellationToken.None);

        Assert.Equal(first.ScheduledFor, second.ScheduledFor);
    }

    [Fact]
    public async Task CancelDeletion_ReactivatesAPendingAccount_AndDoesNothingOtherwise()
    {
        var clock = FixedTimeProvider.AtDefault();
        var accounts = FakeUserAccountRepository.EverySubjectHasAnAccount();
        var cancel = new CancelAccountDeletionUseCase(accounts);

        await cancel.ExecuteAsync(new CancelAccountDeletionCommand(Subject), CancellationToken.None);
        Assert.Empty(accounts.Saved);

        accounts.AccountOf(Subject).ScheduleDeletion(clock.GetUtcNow());
        await cancel.ExecuteAsync(new CancelAccountDeletionCommand(Subject), CancellationToken.None);

        Assert.False(accounts.AccountOf(Subject).IsDeactivated);
        Assert.Single(accounts.Saved);
    }

    [Fact]
    public async Task GetAccountStatus_ReportsDeactivationAndTheDate_AndAnUnknownAccountIsActive()
    {
        var clock = FixedTimeProvider.AtDefault();
        var accounts = FakeUserAccountRepository.Empty();
        var status = new GetAccountStatusUseCase(accounts);

        var unknown = await status.ExecuteAsync(new GetAccountStatusQuery(Subject), CancellationToken.None);
        Assert.False(unknown.IsDeactivated);

        var account = UserAccount.Create(Subject, clock.GetUtcNow());
        account.ScheduleDeletion(clock.GetUtcNow());
        accounts.WithAccount(account);
        var pending = await status.ExecuteAsync(new GetAccountStatusQuery(Subject), CancellationToken.None);

        Assert.True(pending.IsDeactivated);
        Assert.Equal(clock.GetUtcNow().AddDays(14), pending.DeletionScheduledFor);
    }

    [Fact]
    public async Task Export_GathersEveryModuleSectionAndTheAccount()
    {
        var clock = FixedTimeProvider.AtDefault();
        var log = new LifecycleLog();
        var accounts = FakeUserAccountRepository.EverySubjectHasAnAccount();
        var useCase = new ExportAccountDataUseCase(
            accounts,
            [
                new FakeAccountDataContributor("tracking", log, data: new { history = Array.Empty<int>() }),
                new FakeAccountDataContributor("users", log, data: new { profile = "ana" }),
            ],
            clock);

        var export = await useCase.ExecuteAsync(new ExportAccountDataQuery(Subject, "ana@example.com"), CancellationToken.None);

        Assert.Equal(["tracking", "users"], export.Sections.Keys);
        Assert.Equal(clock.GetUtcNow(), export.ExportedAt);
        Assert.Equal("ana@example.com", export.Account.Email);
        Assert.Equal(accounts.AccountOf(Subject).Id, export.Account.Id);
        Assert.Null(export.Account.DeletionScheduledFor);
    }

    [Fact]
    public async Task Export_OfANewAccountHasEmptySectionsInsteadOfAnError()
    {
        var useCase = new ExportAccountDataUseCase(
            FakeUserAccountRepository.Empty(),
            [new FakeAccountDataContributor("lists", new LifecycleLog(), data: new { favorites = Array.Empty<int>() })],
            FixedTimeProvider.AtDefault());

        var export = await useCase.ExecuteAsync(new ExportAccountDataQuery(Subject, null), CancellationToken.None);

        Assert.Single(export.Sections);
        Assert.Null(export.Account.Email);
    }
}
