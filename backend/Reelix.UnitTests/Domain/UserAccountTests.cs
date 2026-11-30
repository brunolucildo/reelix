using Reelix.Domain.Users;
using Reelix.UnitTests.Common;

namespace Reelix.UnitTests.Domain;

public sealed class UserAccountTests
{
    [Fact]
    public void Create_RejectsEmptySupabaseIdentifier()
    {
        Assert.Throws<ArgumentException>(() =>
            UserAccount.Create(Guid.Empty, FixedTimeProvider.DefaultNow));
    }

    [Fact]
    public void Create_StoresStableSupabaseIdentifierAndTheReceivedInstant()
    {
        var supabaseUserId = Guid.NewGuid();

        var account = UserAccount.Create(supabaseUserId, FixedTimeProvider.DefaultNow);

        Assert.NotEqual(Guid.Empty, account.Id);
        Assert.Equal(supabaseUserId, account.SupabaseUserId);
        Assert.Equal(FixedTimeProvider.DefaultNow, account.CreatedAt);
        Assert.Equal(TimeSpan.Zero, account.CreatedAt.Offset);
    }

    [Fact]
    public void ANewAccountIsActiveWithNoDeletion()
    {
        var account = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);

        Assert.False(account.IsDeactivated);
        Assert.False(account.IsPurged);
        Assert.Null(account.DeletionScheduledFor);
        Assert.False(account.IsDueForPurge(FixedTimeProvider.DefaultNow.AddYears(1)));
    }

    [Fact]
    public void ScheduleDeletion_DeactivatesTheAccountAndSetsTheDateFourteenDaysAhead()
    {
        var account = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);
        var now = FixedTimeProvider.DefaultNow.AddDays(3);

        account.ScheduleDeletion(now);

        Assert.True(account.IsDeactivated);
        Assert.Equal(now, account.DeletionRequestedAt);
        Assert.Equal(now.AddDays(14), account.DeletionScheduledFor);
    }

    [Fact]
    public void ScheduleDeletion_AskingAgainKeepsTheFirstDate()
    {
        var account = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);
        account.ScheduleDeletion(FixedTimeProvider.DefaultNow);
        var first = account.DeletionScheduledFor;

        account.ScheduleDeletion(FixedTimeProvider.DefaultNow.AddDays(5));

        Assert.Equal(first, account.DeletionScheduledFor);
        Assert.Equal(FixedTimeProvider.DefaultNow, account.DeletionRequestedAt);
    }

    [Fact]
    public void CancelDeletion_ReactivatesTheAccount()
    {
        var account = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);
        account.ScheduleDeletion(FixedTimeProvider.DefaultNow);

        account.CancelDeletion();

        Assert.False(account.IsDeactivated);
        Assert.Null(account.DeletionRequestedAt);
        Assert.Null(account.DeletionScheduledFor);
    }

    [Fact]
    public void IsDueForPurge_IsTrueFromTheScheduledInstantOn()
    {
        var account = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);
        account.ScheduleDeletion(FixedTimeProvider.DefaultNow);
        var due = account.DeletionScheduledFor!.Value;

        Assert.False(account.IsDueForPurge(due.AddTicks(-1)));
        Assert.True(account.IsDueForPurge(due));
    }

    [Fact]
    public void Purge_CutsTheSupabaseLinkAndKeepsTheTombstone()
    {
        var account = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);
        account.ScheduleDeletion(FixedTimeProvider.DefaultNow);
        var id = account.Id;
        var purgedAt = FixedTimeProvider.DefaultNow.AddDays(15);

        account.Purge(purgedAt);

        Assert.Equal(id, account.Id);
        Assert.Null(account.SupabaseUserId);
        Assert.True(account.IsPurged);
        Assert.True(account.IsDeactivated);
        Assert.Equal(purgedAt, account.PurgedAt);
        Assert.False(account.IsDueForPurge(purgedAt.AddDays(1)));
    }

    [Fact]
    public void Purge_RequiresAScheduledDeletionAndIsIdempotent()
    {
        var account = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);

        Assert.Throws<InvalidOperationException>(() => account.Purge(FixedTimeProvider.DefaultNow));

        account.ScheduleDeletion(FixedTimeProvider.DefaultNow);
        account.Purge(FixedTimeProvider.DefaultNow.AddDays(15));
        var purgedAt = account.PurgedAt;
        account.Purge(FixedTimeProvider.DefaultNow.AddDays(20));

        Assert.Equal(purgedAt, account.PurgedAt);
    }

    [Fact]
    public void APurgedAccountCannotBeScheduledOrCancelledAgain()
    {
        var account = UserAccount.Create(Guid.NewGuid(), FixedTimeProvider.DefaultNow);
        account.ScheduleDeletion(FixedTimeProvider.DefaultNow);
        account.Purge(FixedTimeProvider.DefaultNow.AddDays(15));

        Assert.Throws<InvalidOperationException>(() => account.ScheduleDeletion(FixedTimeProvider.DefaultNow));
        Assert.Throws<InvalidOperationException>(account.CancelDeletion);
    }
}
