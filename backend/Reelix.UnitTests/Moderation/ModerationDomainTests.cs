using Reelix.Domain.Moderation;
using Reelix.Domain.Ratings;
using Reelix.Domain.Users;
using Reelix.UnitTests.Common;

namespace Reelix.UnitTests.Moderation;

/// <summary>The rules of reports, blocks and the owner's hide actions (spec 0030).</summary>
public sealed class ModerationDomainTests
{
    private static readonly DateTimeOffset Now = FixedTimeProvider.DefaultNow;
    private static readonly Guid Reporter = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Owner = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static Report NewReport(string? details = null, string? snapshot = "texto") => Report.Create(
        Reporter, ReportTargetType.Comment, Guid.NewGuid(), Owner, ReportReason.Spam, details, snapshot, Now);

    [Fact]
    public void Report_StartsOpenWithTheReporterAndTheSavedContent()
    {
        var report = NewReport("  é propaganda  ", "texto original");

        Assert.Equal(ReportStatus.Open, report.Status);
        Assert.Equal(Reporter, report.ReporterAccountId);
        Assert.Equal("é propaganda", report.Details);
        Assert.Equal("texto original", report.Snapshot);
        Assert.Null(report.ClosedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Report_TreatsBlankDetailsAsNone(string? details) => Assert.Null(NewReport(details).Details);

    [Fact]
    public void Report_AcceptsThreeHundredCharactersAndRefusesMore()
    {
        Assert.Equal(300, NewReport(new string('a', 300)).Details!.Length);
        Assert.Throws<ArgumentException>(() => NewReport(new string('a', 301)));
    }

    [Fact]
    public void Report_TruncatesTheSavedContentToItsLimit() =>
        Assert.Equal(ReportPolicy.MaxSnapshotLength, NewReport(snapshot: new string('x', 9000)).Snapshot!.Length);

    [Fact]
    public void Report_RefusesYourOwnContentAndEmptyIds()
    {
        Assert.Throws<ArgumentException>(() => Report.Create(
            Owner, ReportTargetType.Comment, Guid.NewGuid(), Owner, ReportReason.Spam, null, null, Now));
        Assert.Throws<ArgumentException>(() => Report.Create(
            Reporter, ReportTargetType.Comment, Guid.Empty, Owner, ReportReason.Spam, null, null, Now));
        Assert.Throws<ArgumentException>(() => Report.Create(
            Reporter, ReportTargetType.Comment, Guid.NewGuid(), Owner, (ReportReason)99, null, null, Now));
    }

    [Fact]
    public void Close_ClosesOnceAndIsIdempotent()
    {
        var report = NewReport();

        Assert.True(report.Close(ReportStatus.Resolved, Now.AddHours(1)));
        Assert.False(report.Close(ReportStatus.Dismissed, Now.AddHours(2)));

        Assert.Equal(ReportStatus.Resolved, report.Status);
        Assert.Equal(Now.AddHours(1), report.ClosedAt);
        Assert.Throws<ArgumentException>(() => NewReport().Close(ReportStatus.Open, Now));
    }

    [Fact]
    public void IsExpired_OnlyForAClosedReportOlderThanTwelveMonths()
    {
        var open = NewReport();
        var closed = NewReport();
        closed.Close(ReportStatus.Dismissed, Now);

        Assert.False(open.IsExpired(Now.AddYears(5)));
        Assert.False(closed.IsExpired(Now.AddDays(364)));
        Assert.True(closed.IsExpired(Now.AddDays(365)));
    }

    [Fact]
    public void Block_RefusesBlockingYourself()
    {
        Assert.Throws<ArgumentException>(() => Block.Create(Reporter, Reporter, Now));
        var block = Block.Create(Reporter, Owner, Now);
        Assert.Equal(Reporter, block.BlockerAccountId);
        Assert.Equal(Owner, block.BlockedAccountId);
    }

    [Fact]
    public void HiddenComment_StaysBlockedWhenTheAuthorEditsIt()
    {
        var comment = UserComment.Create(Owner, Guid.NewGuid(), ReviewTargetType.Movie, null, "texto", false, ReviewAudience.Public, false, false, Now);
        comment.Hide(Now);

        comment.Update("outro texto", false, ReviewAudience.Public, false, false, Now.AddMinutes(1));

        Assert.Equal(CommentModerationStatus.Blocked, comment.ModerationStatus);
    }

    [Fact]
    public void HiddenRating_StaysPrivateWhateverTheAuthorSets()
    {
        var rating = UserRating.Create(Owner, Guid.NewGuid(), ReviewTargetType.Movie, null, 4.5m, ReviewAudience.Public, Now);
        rating.Hide(Now);

        rating.Update(5m, ReviewAudience.Public, Now.AddMinutes(1));

        Assert.Equal(ReviewAudience.Private, rating.Audience);
        Assert.True(rating.HiddenByModerator);
        Assert.Equal(5m, rating.Value);
    }

    [Fact]
    public void HiddenProfile_ReturnsToTheNeutralDefaultAndLeavesTheDiscovery()
    {
        var profile = UserProfile.Create(Owner);
        profile.Update("Ana", "bio", true, false, false, Now, isDiscoverable: true);
        profile.SetAvatar("robot");

        profile.HideByModerator();

        Assert.Null(profile.DisplayName);
        Assert.Null(profile.Biography);
        Assert.Null(profile.AvatarKey);
        Assert.False(profile.ProfileIsPublic);
        Assert.False(profile.IsDiscoverable);
    }
}
