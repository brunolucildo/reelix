using Reelix.Application.Moderation;
using Reelix.Application.Social;
using Reelix.Application.Users;
using Reelix.Domain.Social;
using Reelix.Domain.Users;
using Reelix.UnitTests.Common;
using Reelix.UnitTests.Support;

namespace Reelix.UnitTests.Social;

/// <summary>Friends, friend requests and people search carry the avatar the other person chose (spec 0033, R3).</summary>
public sealed class SocialAvatarKeyTests
{
    private static readonly DateTimeOffset Moment = new(2030, 1, 2, 3, 4, 5, TimeSpan.Zero);

    private static readonly Guid WithAvatar = Guid.NewGuid();

    private static readonly Guid WithInitials = Guid.NewGuid();

    private static ProfileCard Card(Guid accountId, string name, string? avatarKey) =>
        new(accountId, name, null, avatarKey, true, true, new SharingWindow(false, null), false, new SharingWindow(false, null));

    private static readonly ProfileCard[] Cards =
    [
        Card(WithAvatar, "Ana", "robot"),
        Card(WithInitials, "Bruno", null),
    ];

    private static RelationshipView Relationship(Guid other) =>
        new(Guid.NewGuid(), other, FriendRelationshipStatus.Accepted, other, Moment, Moment);

    private static IFriendRelationshipReader Relationships() =>
        StubRepository<IFriendRelationshipReader>.Create((method, _) => method.Name switch
        {
            nameof(IFriendRelationshipReader.GetWithAsync) =>
                Task.FromResult<IReadOnlyDictionary<Guid, RelationshipView>>(new Dictionary<Guid, RelationshipView>()),
            _ => Task.FromResult<IReadOnlyList<RelationshipView>>([Relationship(WithAvatar), Relationship(WithInitials)]),
        });

    private static IUserProfileDirectory Profiles() =>
        StubRepository<IUserProfileDirectory>.Create((method, _) => method.Name switch
        {
            nameof(IUserProfileDirectory.SearchDiscoverableAsync) => Task.FromResult<IReadOnlyList<ProfileCard>>(Cards),
            _ => Task.FromResult<IReadOnlyDictionary<Guid, ProfileCard>>(Cards.ToDictionary(card => card.AccountId)),
        });

    private static IBlockDirectory NoBlocks() =>
        StubRepository<IBlockDirectory>.Create((_, _) => Task.FromResult<IReadOnlySet<Guid>>(new HashSet<Guid>()));

    private static Dictionary<Guid, string?> AvatarsOf(IEnumerable<(Guid AccountId, string? AvatarKey)> items) =>
        items.ToDictionary(item => item.AccountId, item => item.AvatarKey);

    [Fact]
    public async Task Friends_CarryTheAvatarKeyOfEachFriend()
    {
        var useCase = new GetFriendsUseCase(
            FakeUserAccountRepository.EverySubjectHasAnAccount(),
            Relationships(),
            Profiles(),
            FakeInactiveAccountDirectory.None());

        var page = (await useCase.ExecuteAsync(new GetFriendsQuery(Guid.NewGuid(), null), CancellationToken.None)).Friends;

        var avatars = AvatarsOf(page.Items.Select(item => (item.AccountId, item.AvatarKey)));
        Assert.Equal("robot", avatars[WithAvatar]);
        Assert.Null(avatars[WithInitials]);
    }

    [Fact]
    public async Task FriendRequests_CarryTheAvatarKeyOfTheOtherPerson()
    {
        var useCase = new GetFriendRequestsUseCase(
            FakeUserAccountRepository.EverySubjectHasAnAccount(),
            Relationships(),
            Profiles(),
            FakeInactiveAccountDirectory.None());

        var page = (await useCase.ExecuteAsync(new GetFriendRequestsQuery(Guid.NewGuid(), true, null), CancellationToken.None)).Requests;

        var avatars = AvatarsOf(page.Items.Select(item => (item.AccountId, item.AvatarKey)));
        Assert.Equal("robot", avatars[WithAvatar]);
        Assert.Null(avatars[WithInitials]);
    }

    [Fact]
    public async Task Search_CarriesTheAvatarKeyOfEachPersonFound()
    {
        var useCase = new SearchSocialUsersUseCase(
            FakeUserAccountRepository.EverySubjectHasAnAccount(),
            Profiles(),
            Relationships(),
            NoBlocks());

        var result = await useCase.ExecuteAsync(new SearchSocialUsersQuery(Guid.NewGuid(), "an", 20), CancellationToken.None);

        var avatars = AvatarsOf(result.Users.Select(item => (item.AccountId, item.AvatarKey)));
        Assert.Equal("robot", avatars[WithAvatar]);
        Assert.Null(avatars[WithInitials]);
    }
}
