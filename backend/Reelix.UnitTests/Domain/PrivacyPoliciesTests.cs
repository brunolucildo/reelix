using Reelix.Application.Common;
using Reelix.Domain.Ratings;
using Reelix.Domain.Users;

namespace Reelix.UnitTests.Domain;

/// <summary>
/// The privacy and consent rules spec 0016 moved out of the repositories (§4.1), tested without a
/// database: display name, discoverability, profile visibility, sharing windows, comment
/// visibility and masking, and the PostgreSQL order of ids used by the feed.
/// </summary>
public sealed class PrivacyPoliciesTests
{
    [Theory]
    [InlineData(null, "Usuário Reelix")]
    [InlineData("", "Usuário Reelix")]
    [InlineData("   ", "Usuário Reelix")]
    [InlineData("Ana", "Ana")]
    public void DisplayName_FallsBackToTheAnonymousName(string? stored, string shown) =>
        Assert.Equal(shown, DisplayNamePolicy.Shown(stored));

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void Discovery_AllowsPublicOrDiscoverableProfiles(bool isPublic, bool discoverable, bool expected)
    {
        var profile = UserProfile.Create(Guid.NewGuid());
        profile.Update("Ana", null, isPublic, false, false, DateTimeOffset.UnixEpoch, isDiscoverable: discoverable);

        Assert.Equal(expected, ProfileDiscovery.Allows(isPublic, discoverable));
        Assert.Equal(expected, ProfileDiscovery.IsDiscoverable.Compile()(profile));
    }

    [Theory]
    [InlineData(false, false, false, false, false)]
    [InlineData(false, false, true, false, true)]
    [InlineData(false, false, false, true, true)]
    [InlineData(false, true, false, false, true)]
    public void ProfileVisibility_AddsTheOwnerAndActiveRelationships(
        bool isPublic, bool discoverable, bool owner, bool related, bool expected) =>
        Assert.Equal(expected, ProfileDiscovery.IsVisibleTo(isPublic, discoverable, owner, related));

    [Fact]
    public void SharingWindow_SharesOnlyFromItsStart()
    {
        var since = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var open = new SharingWindow(true, since);

        Assert.False(open.Allows(since.AddTicks(-1)));
        Assert.True(open.Allows(since));
        Assert.False(new SharingWindow(false, since).Allows(since.AddDays(1)));
        Assert.False(new SharingWindow(true, null).Allows(since));
        Assert.Null(SharingWindow.Closed.OpenSince);
    }

    [Fact]
    public void Comments_AreListedWhenPublishedAndPublicOrOwn()
    {
        var owner = Guid.NewGuid();
        var viewer = Guid.NewGuid();
        var listed = CommentVisibility.ListedTo(viewer).Compile();
        var revealable = CommentVisibility.RevealableTo(viewer).Compile();
        var publicComment = Comment(owner, ReviewAudience.Public, pending: false);
        var privateComment = Comment(owner, ReviewAudience.Private, pending: false);
        var pendingComment = Comment(owner, ReviewAudience.Public, pending: true);
        var ownPending = Comment(viewer, ReviewAudience.Private, pending: true);
        var ownPrivate = Comment(viewer, ReviewAudience.Private, pending: false);

        Assert.True(listed(publicComment));
        Assert.False(listed(privateComment));
        Assert.False(listed(pendingComment));
        Assert.True(listed(ownPending));
        Assert.True(revealable(publicComment));
        Assert.False(revealable(privateComment));
        Assert.False(revealable(ownPending));
        Assert.True(revealable(ownPrivate));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public void Comments_AreMaskedWhenFlaggedAsSpoiler(bool containsSpoiler, bool possibleSpoiler, bool masked) =>
        Assert.Equal(masked, CommentVisibility.IsMasked(containsSpoiler, possibleSpoiler));

    [Fact]
    public void TimelineIds_FollowTheDatabaseUuidOrder()
    {
        var low = Guid.Parse("0fffffff-ffff-ffff-ffff-ffffffffffff");
        var high = Guid.Parse("10000000-0000-0000-0000-000000000000");
        var at = DateTimeOffset.UnixEpoch;

        Assert.True(TimelinePosition.CompareIds(low, high) < 0);
        Assert.True(TimelinePosition.NewestFirst(at, high, at, low) < 0);
        Assert.True(TimelinePosition.NewestFirst(at.AddSeconds(1), low, at, high) < 0);
    }

    private static UserComment Comment(Guid owner, ReviewAudience audience, bool pending) =>
        UserComment.Create(owner, Guid.NewGuid(), ReviewTargetType.Movie, null, "Texto", false, audience,
            requestAutomatedAnalysis: pending, automatedAnalysisEnabled: pending, DateTimeOffset.UnixEpoch);
}
