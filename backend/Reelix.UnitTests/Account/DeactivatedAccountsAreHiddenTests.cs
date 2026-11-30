using Reelix.Application.Authentication;
using Reelix.Application.Social;
using Reelix.Application.Users;
using Reelix.Domain.Social;
using Reelix.UnitTests.Common;
using Reelix.UnitTests.Support;

namespace Reelix.UnitTests.Account;

/// <summary>Friends and requests of a deactivated account disappear from the lists of the others (spec 0027, R5).</summary>
public sealed class DeactivatedAccountsAreHiddenTests
{
    private static readonly DateTimeOffset Moment = new(2030, 1, 2, 3, 4, 5, TimeSpan.Zero);

    private static RelationshipView Relationship(Guid other) =>
        new(Guid.NewGuid(), other, FriendRelationshipStatus.Accepted, other, Moment, Moment);

    private static IFriendRelationshipReader ReaderReturning(params RelationshipView[] items) =>
        StubRepository<IFriendRelationshipReader>.Create((_, _) =>
            Task.FromResult<IReadOnlyList<RelationshipView>>(items));

    private static IUserProfileDirectory NoCards() =>
        StubRepository<IUserProfileDirectory>.Create((_, _) =>
            Task.FromResult<IReadOnlyDictionary<Guid, ProfileCard>>(new Dictionary<Guid, ProfileCard>()));

    [Fact]
    public async Task Friends_OmitsTheDeactivatedOnesAndKeepsTheRest()
    {
        var gone = Guid.NewGuid();
        var stays = Guid.NewGuid();
        var useCase = new GetFriendsUseCase(
            FakeUserAccountRepository.EverySubjectHasAnAccount(),
            ReaderReturning(Relationship(gone), Relationship(stays)),
            NoCards(),
            FakeInactiveAccountDirectory.None().With(gone));

        var page = (await useCase.ExecuteAsync(new GetFriendsQuery(Guid.NewGuid(), null), CancellationToken.None)).Friends;

        Assert.Equal([stays], page.Items.Select(item => item.AccountId));
    }

    [Fact]
    public async Task FriendRequests_OmitsTheDeactivatedOnesAndKeepsTheRest()
    {
        var gone = Guid.NewGuid();
        var stays = Guid.NewGuid();
        var useCase = new GetFriendRequestsUseCase(
            FakeUserAccountRepository.EverySubjectHasAnAccount(),
            ReaderReturning(Relationship(stays), Relationship(gone)),
            NoCards(),
            FakeInactiveAccountDirectory.None().With(gone));

        var page = (await useCase.ExecuteAsync(new GetFriendRequestsQuery(Guid.NewGuid(), true, null), CancellationToken.None)).Requests;

        Assert.Equal([stays], page.Items.Select(item => item.AccountId));
    }
}
