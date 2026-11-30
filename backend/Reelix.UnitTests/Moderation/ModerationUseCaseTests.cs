using Reelix.Application.Errors;
using Reelix.Application.Moderation;
using Reelix.Application.Notifications;
using Reelix.Application.Social;
using Reelix.Application.Users;
using Reelix.Domain.Moderation;
using Reelix.Domain.Users;
using Reelix.UnitTests.Common;
using Reelix.UnitTests.Support;

namespace Reelix.UnitTests.Moderation;

/// <summary>The report, block and owner flows of spec 0030 over in-memory fakes.</summary>
public sealed class ModerationUseCaseTests
{
    private static readonly Guid ReporterSubject = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid AuthorSubject = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly FixedTimeProvider _clock = FixedTimeProvider.AtDefault();
    private readonly FakeUserAccountRepository _accounts = FakeUserAccountRepository.EverySubjectHasAnAccount();
    private readonly FakeReports _reports = new();
    private readonly FakeBlocks _blocks = new();
    private readonly FakeContent _comments = new(ReportTargetType.Comment);
    private readonly FakeFriendships _friendships = new();
    private readonly FakeNotifications _notifications = new();
    private readonly FakeProfiles _profiles = new();

    private Guid Reporter => _accounts.GetAccountId(ReporterSubject);

    private Guid Author => _accounts.GetAccountId(AuthorSubject);

    private ReportContentUseCase ReportUseCase => new(_accounts, [_comments], _reports, _clock);

    private BlockPersonUseCase BlockUseCase => new(_accounts, _blocks, _friendships, _notifications, _clock);

    private ResolveReportUseCase ResolveUseCase => new(_reports, [_comments], _clock);

    private async Task<Guid> ReportACommentAsync(string text = "texto ofensivo")
    {
        var commentId = Guid.NewGuid();
        _comments.Add(commentId, Author, text);
        var result = await ReportUseCase.ExecuteAsync(
            new ReportContentCommand(ReporterSubject, "comment", commentId, "harassment", "mensagem"),
            CancellationToken.None);
        return result.ReportId!.Value;
    }

    [Fact]
    public async Task Report_OfAVisibleComment_SavesTheReportWithTheContentAsItWas()
    {
        var reportId = await ReportACommentAsync("texto original");

        var report = Assert.Single(_reports.Items);
        Assert.Equal(reportId, report.Id);
        Assert.Equal(Reporter, report.ReporterAccountId);
        Assert.Equal(Author, report.TargetOwnerAccountId);
        Assert.Equal(ReportReason.Harassment, report.Reason);
        Assert.Equal("mensagem", report.Details);
        Assert.Equal("texto original", report.Snapshot);
        Assert.Equal(ReportStatus.Open, report.Status);
    }

    [Fact]
    public async Task Report_AgainWhileOpen_ReturnsTheSameReportWithoutDuplicating()
    {
        var reportId = await ReportACommentAsync();
        var commentId = _reports.Items.Single().TargetId;

        var again = await ReportUseCase.ExecuteAsync(
            new ReportContentCommand(ReporterSubject, "comment", commentId, "spam", null),
            CancellationToken.None);

        Assert.Equal(reportId, again.ReportId);
        Assert.False(again.Created);
        Assert.Single(_reports.Items);
        Assert.Equal(ReportReason.Harassment, _reports.Items.Single().Reason);
    }

    [Fact]
    public async Task Report_AfterTheFirstWasClosed_OpensANewOne()
    {
        await ReportACommentAsync();
        var first = _reports.Items.Single();
        first.Close(ReportStatus.Dismissed, _clock.GetUtcNow());

        var again = await ReportUseCase.ExecuteAsync(
            new ReportContentCommand(ReporterSubject, "comment", first.TargetId, "spam", null),
            CancellationToken.None);

        Assert.True(again.Created);
        Assert.Equal(2, _reports.Items.Count);
    }

    [Fact]
    public async Task Report_OfWhatTheCallerCannotSeeOrOwns_IsNotFound()
    {
        var invisible = await ReportUseCase.ExecuteAsync(
            new ReportContentCommand(ReporterSubject, "comment", Guid.NewGuid(), "spam", null),
            CancellationToken.None);
        var ownId = Guid.NewGuid();
        _comments.Add(ownId, Reporter, "meu texto");
        var own = await ReportUseCase.ExecuteAsync(
            new ReportContentCommand(ReporterSubject, "comment", ownId, "spam", null),
            CancellationToken.None);
        var noReader = await ReportUseCase.ExecuteAsync(
            new ReportContentCommand(ReporterSubject, "profile", Guid.NewGuid(), "spam", null),
            CancellationToken.None);

        Assert.All([invisible, own, noReader], result => Assert.Null(result.ReportId));
        Assert.Empty(_reports.Items);
    }

    [Theory]
    [InlineData("post", "spam")]
    [InlineData("comment", "tedio")]
    [InlineData("", "spam")]
    public async Task Report_WithAnUnknownTypeOrReason_IsInvalid(string type, string reason) =>
        await Assert.ThrowsAsync<ArgumentException>(() => ReportUseCase.ExecuteAsync(
            new ReportContentCommand(ReporterSubject, type, Guid.NewGuid(), reason, null),
            CancellationToken.None));

    [Fact]
    public async Task Report_WithLongDetails_IsInvalid()
    {
        var commentId = Guid.NewGuid();
        _comments.Add(commentId, Author, "texto");

        await Assert.ThrowsAsync<ArgumentException>(() => ReportUseCase.ExecuteAsync(
            new ReportContentCommand(ReporterSubject, "comment", commentId, "spam", new string('a', 301)),
            CancellationToken.None));
    }

    [Fact]
    public async Task Block_SavesTheBlockEndsTheFriendshipAndCleansTheInboxOfTheBlocker()
    {
        var result = await BlockUseCase.ExecuteAsync(new BlockPersonCommand(ReporterSubject, Author), CancellationToken.None);

        Assert.True(result.Blocked);
        Assert.Equal((Reporter, Author), Assert.Single(_blocks.Items));
        Assert.Equal((Reporter, Author), Assert.Single(_friendships.Ended));
        Assert.Equal((Reporter, Author), Assert.Single(_notifications.Removed));
    }

    [Fact]
    public async Task Block_Twice_IsTheSameResultWithOneBlock()
    {
        await BlockUseCase.ExecuteAsync(new BlockPersonCommand(ReporterSubject, Author), CancellationToken.None);
        var again = await BlockUseCase.ExecuteAsync(new BlockPersonCommand(ReporterSubject, Author), CancellationToken.None);

        Assert.True(again.Blocked);
        Assert.Single(_blocks.Items);
    }

    [Fact]
    public async Task Block_OfYourselfAnUnknownOrADeactivatedAccount_IsNotFound()
    {
        _accounts.AccountOf(AuthorSubject).ScheduleDeletion(_clock.GetUtcNow());

        var self = await BlockUseCase.ExecuteAsync(new BlockPersonCommand(ReporterSubject, Reporter), CancellationToken.None);
        var unknown = await BlockUseCase.ExecuteAsync(new BlockPersonCommand(ReporterSubject, Guid.NewGuid()), CancellationToken.None);
        var deactivated = await BlockUseCase.ExecuteAsync(new BlockPersonCommand(ReporterSubject, Author), CancellationToken.None);

        Assert.All([self, unknown, deactivated], result => Assert.False(result.Blocked));
        Assert.Empty(_blocks.Items);
        Assert.Empty(_friendships.Ended);
    }

    [Fact]
    public async Task Unblock_RemovesTheBlockAndNothingElse_AndIsIdempotent()
    {
        await BlockUseCase.ExecuteAsync(new BlockPersonCommand(ReporterSubject, Author), CancellationToken.None);
        var unblock = new UnblockPersonUseCase(_accounts, _blocks);

        await unblock.ExecuteAsync(new UnblockPersonCommand(ReporterSubject, Author), CancellationToken.None);
        await unblock.ExecuteAsync(new UnblockPersonCommand(ReporterSubject, Author), CancellationToken.None);

        Assert.Empty(_blocks.Items);
        Assert.Single(_friendships.Ended);
    }

    [Fact]
    public async Task BlockedPeople_ShowTheNameTheyShowOrTheAnonymousOneWhenTheAccountWasErased()
    {
        var erased = Guid.NewGuid();
        _accounts.AccountOf(Guid.NewGuid());
        _blocks.Items.Add((Reporter, Author));
        _blocks.Items.Add((Reporter, erased));
        _profiles.Names[Author] = "Carla";

        var people = await new GetBlockedPeopleUseCase(_accounts, _blocks, _profiles)
            .ExecuteAsync(new GetBlockedPeopleQuery(ReporterSubject), CancellationToken.None);

        Assert.Equal(["Carla", "Usuário Reelix"], people.Items.Select(person => person.DisplayName).Order().ToArray());
    }

    [Fact]
    public async Task BlockedPeople_ComeInPagesWithTheTotal()
    {
        _accounts.AccountOf(Guid.NewGuid());
        for (var index = 0; index < 25; index++)
        {
            _blocks.Items.Add((Reporter, Guid.NewGuid()));
        }

        var useCase = new GetBlockedPeopleUseCase(_accounts, _blocks, _profiles);
        var first = await useCase.ExecuteAsync(new GetBlockedPeopleQuery(ReporterSubject), CancellationToken.None);
        var second = await useCase.ExecuteAsync(new GetBlockedPeopleQuery(ReporterSubject, 2, 20), CancellationToken.None);

        Assert.Equal((20, 1, 20, 25), (first.Items.Count, first.Page, first.PageSize, first.TotalCount));
        Assert.Equal((5, 2, 25), (second.Items.Count, second.Page, second.TotalCount));
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task BlockedPeople_RejectAPageOutOfRange(int page, int pageSize)
    {
        _accounts.AccountOf(Guid.NewGuid());

        await Assert.ThrowsAsync<ArgumentException>(() => new GetBlockedPeopleUseCase(_accounts, _blocks, _profiles)
            .ExecuteAsync(new GetBlockedPeopleQuery(ReporterSubject, page, pageSize), CancellationToken.None));
    }

    [Fact]
    public async Task Resolve_Hide_HidesTheContentAndClosesTheReportAsResolved()
    {
        var reportId = await ReportACommentAsync();
        var commentId = _reports.Items.Single().TargetId;

        var detail = await ResolveUseCase.ExecuteAsync(new ResolveReportCommand(reportId, "hide"), CancellationToken.None);

        Assert.Equal("resolved", detail!.Report.Status);
        Assert.Contains(commentId, _comments.Hidden);
        Assert.Equal(_clock.GetUtcNow(), _reports.Items.Single().ClosedAt);
    }

    [Fact]
    public async Task Resolve_Dismiss_ClosesTheReportAndLeavesTheContent()
    {
        var reportId = await ReportACommentAsync();

        var detail = await ResolveUseCase.ExecuteAsync(new ResolveReportCommand(reportId, "dismiss"), CancellationToken.None);

        Assert.Equal("dismissed", detail!.Report.Status);
        Assert.Empty(_comments.Hidden);
    }

    [Fact]
    public async Task Resolve_Twice_KeepsTheFirstAnswer()
    {
        var reportId = await ReportACommentAsync();
        await ResolveUseCase.ExecuteAsync(new ResolveReportCommand(reportId, "hide"), CancellationToken.None);
        _clock.Advance(TimeSpan.FromDays(1));

        var again = await ResolveUseCase.ExecuteAsync(new ResolveReportCommand(reportId, "dismiss"), CancellationToken.None);

        Assert.Equal("resolved", again!.Report.Status);
        Assert.Single(_comments.Hidden);
    }

    [Fact]
    public async Task Resolve_HideOfContentThatNoLongerExists_IsAConflictAndTheReportStaysOpen()
    {
        var reportId = await ReportACommentAsync();
        _comments.Remove(_reports.Items.Single().TargetId);

        await Assert.ThrowsAsync<ConflictError>(() => ResolveUseCase.ExecuteAsync(
            new ResolveReportCommand(reportId, "hide"), CancellationToken.None));

        Assert.Equal(ReportStatus.Open, _reports.Items.Single().Status);
    }

    [Fact]
    public async Task Resolve_UnknownReportOrAction_IsNotFoundOrInvalid()
    {
        Assert.Null(await ResolveUseCase.ExecuteAsync(new ResolveReportCommand(Guid.NewGuid(), "hide"), CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => ResolveUseCase.ExecuteAsync(
            new ResolveReportCommand(Guid.NewGuid(), "delete"), CancellationToken.None));
    }

    [Fact]
    public async Task GetReport_ShowsTheContentAsReportedAndAsItIsNow()
    {
        var reportId = await ReportACommentAsync("texto original");
        _comments.Edit(_reports.Items.Single().TargetId, "texto editado");

        var detail = await new GetReportUseCase(_reports, [_comments])
            .ExecuteAsync(new GetReportQuery(reportId), CancellationToken.None);

        Assert.Equal("texto original", detail!.SavedContent);
        Assert.Equal("texto editado", detail.CurrentContent);
        Assert.Null(await new GetReportUseCase(_reports, [_comments])
            .ExecuteAsync(new GetReportQuery(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task ListReports_FiltersByStateOldestFirstAndValidatesTheQuery()
    {
        var first = await ReportACommentAsync();
        _clock.Advance(TimeSpan.FromMinutes(1));
        var secondComment = Guid.NewGuid();
        _comments.Add(secondComment, Author, "outro");
        var second = (await ReportUseCase.ExecuteAsync(
            new ReportContentCommand(ReporterSubject, "comment", secondComment, "spam", null),
            CancellationToken.None)).ReportId!.Value;
        await ResolveUseCase.ExecuteAsync(new ResolveReportCommand(first, "dismiss"), CancellationToken.None);
        var list = new ListReportsUseCase(_reports);

        var open = await list.ExecuteAsync(new ListReportsQuery("open", 1, 10), CancellationToken.None);
        var all = await list.ExecuteAsync(new ListReportsQuery(null, 1, 10), CancellationToken.None);

        Assert.Equal([second], open.Items.Select(item => item.Id));
        Assert.Equal([first, second], all.Items.Select(item => item.Id));
        await Assert.ThrowsAsync<ArgumentException>(() => list.ExecuteAsync(new ListReportsQuery("tudo", 1, 10), CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => list.ExecuteAsync(new ListReportsQuery(null, 0, 10), CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => list.ExecuteAsync(new ListReportsQuery(null, 1, 101), CancellationToken.None));
    }

    [Fact]
    public async Task PurgeExpired_ErasesOnlyClosedReportsPastTwelveMonths()
    {
        var closed = await ReportACommentAsync();
        await ResolveUseCase.ExecuteAsync(new ResolveReportCommand(closed, "dismiss"), CancellationToken.None);
        var openComment = Guid.NewGuid();
        _comments.Add(openComment, Author, "aberta");
        await ReportUseCase.ExecuteAsync(new ReportContentCommand(ReporterSubject, "comment", openComment, "spam", null), CancellationToken.None);
        _clock.Advance(TimeSpan.FromDays(366));

        var erased = await new PurgeExpiredReportsUseCase(_reports, _clock).ExecuteAsync(CancellationToken.None);

        Assert.Equal(1, erased);
        Assert.Equal(ReportStatus.Open, Assert.Single(_reports.Items).Status);
    }

    private sealed class FakeReports : IReportRepository
    {
        public List<Report> Items { get; } = [];

        public Task<Report?> FindOpenAsync(Guid reporterAccountId, ReportTargetType targetType, Guid targetId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.SingleOrDefault(report => report.ReporterAccountId == reporterAccountId &&
                report.TargetType == targetType && report.TargetId == targetId && report.Status == ReportStatus.Open));

        public Task AddAsync(Report report, CancellationToken cancellationToken)
        {
            Items.Add(report);
            return Task.CompletedTask;
        }

        public Task<Report?> GetAsync(Guid reportId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.SingleOrDefault(report => report.Id == reportId));

        public Task<ReportPage> ListAsync(ReportStatus? status, int page, int pageSize, CancellationToken cancellationToken)
        {
            var query = Items.Where(report => status is null || report.Status == status).OrderBy(report => report.CreatedAt).ToArray();
            return Task.FromResult(new ReportPage(query.Skip((page - 1) * pageSize).Take(pageSize).ToArray(), query.Length));
        }

        public Task SaveAsync(Report report, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<int> DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
            Task.FromResult(Items.RemoveAll(report => report.IsExpired(now)));
    }

    private sealed class FakeBlocks : IBlockStore, IBlockDirectory
    {
        public List<(Guid Blocker, Guid Blocked)> Items { get; } = [];

        public Task<bool> AddIfMissingAsync(Block block, CancellationToken cancellationToken)
        {
            var pair = (block.BlockerAccountId, block.BlockedAccountId);
            if (Items.Contains(pair))
            {
                return Task.FromResult(false);
            }

            Items.Add(pair);
            return Task.FromResult(true);
        }

        public Task<bool> RemoveAsync(Guid blockerAccountId, Guid blockedAccountId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.Remove((blockerAccountId, blockedAccountId)));

        public Task<BlockPage> ListByBlockerAsync(Guid blockerAccountId, int page, int pageSize, CancellationToken cancellationToken)
        {
            var all = Items.Where(item => item.Blocker == blockerAccountId).ToArray();
            var items = all.Skip((page - 1) * pageSize).Take(pageSize)
                .Select(item => Block.Create(item.Blocker, item.Blocked, FixedTimeProvider.DefaultNow)).ToArray();
            return Task.FromResult(new BlockPage(items, all.Length));
        }

        public Task<IReadOnlySet<Guid>> GetBlockedWithAsync(Guid accountId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlySet<Guid>>(Items.Where(item => item.Blocker == accountId || item.Blocked == accountId)
                .Select(item => item.Blocker == accountId ? item.Blocked : item.Blocker).ToHashSet());
    }

    private sealed class FakeContent(ReportTargetType type) : IReportTargetReader, IReportedContentModerator
    {
        private readonly Dictionary<Guid, (Guid Owner, string Text)> _content = [];

        public ReportTargetType TargetType => type;

        public HashSet<Guid> Hidden { get; } = [];

        public void Add(Guid id, Guid owner, string text) => _content[id] = (owner, text);

        public void Edit(Guid id, string text) => _content[id] = (_content[id].Owner, text);

        public void Remove(Guid id) => _content.Remove(id);

        public Task<ReportableContent?> FindVisibleToAsync(Guid reporterAccountId, Guid targetId, CancellationToken cancellationToken) =>
            Task.FromResult(_content.TryGetValue(targetId, out var item) && item.Owner != reporterAccountId
                ? new ReportableContent(item.Owner, item.Text)
                : null);

        public Task<string?> DescribeCurrentAsync(Guid targetId, CancellationToken cancellationToken) =>
            Task.FromResult(_content.TryGetValue(targetId, out var item) ? item.Text : null);

        public Task<bool> HideAsync(Guid targetId, CancellationToken cancellationToken)
        {
            if (!_content.ContainsKey(targetId))
            {
                return Task.FromResult(false);
            }

            Hidden.Add(targetId);
            return Task.FromResult(true);
        }
    }

    private sealed class FakeFriendships : IFriendshipTerminator
    {
        public List<(Guid First, Guid Second)> Ended { get; } = [];

        public Task EndBetweenAsync(Guid firstAccountId, Guid secondAccountId, CancellationToken cancellationToken)
        {
            Ended.Add((firstAccountId, secondAccountId));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeNotifications : INotificationsAboutAccount
    {
        public List<(Guid Recipient, Guid About)> Removed { get; } = [];

        public Task RemoveAsync(Guid recipientAccountId, Guid aboutAccountId, CancellationToken cancellationToken)
        {
            Removed.Add((recipientAccountId, aboutAccountId));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeProfiles : IUserProfileDirectory
    {
        public Dictionary<Guid, string> Names { get; } = [];

        public Task<IReadOnlyDictionary<Guid, ProfileCard>> GetCardsAsync(IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<Guid, ProfileCard>>(accountIds.Where(Names.ContainsKey).ToDictionary(
                id => id,
                id => new ProfileCard(id, Names[id], null, null, true, true, new SharingWindow(false, null), false, new SharingWindow(false, null))));

        public Task<IReadOnlyList<ProfileCard>> SearchDiscoverableAsync(Guid excludedAccountId, string namePrefix, int limit, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ProfileCard>>([]);
    }
}
