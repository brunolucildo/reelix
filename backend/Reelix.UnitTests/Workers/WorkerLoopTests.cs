using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Reelix.Api.Authentication.Workers;
using Reelix.Api.Notifications.Workers;
using Reelix.Api.Ratings;
using Reelix.Application.Authentication;
using Reelix.Application.Notifications;
using Reelix.Application.Ratings;
using Reelix.Domain.Notifications;
using Reelix.Domain.Social;
using Reelix.UnitTests.Common;
using Reelix.UnitTests.Support;

namespace Reelix.UnitTests.Workers;

/// <summary>
/// The three background workers (spec 0021, R11): each runs a cycle at start, runs again after its
/// interval, survives a failed cycle (logs it and retries later) and stops when the host stops.
/// Time is a fake clock; the test advances it only once the worker is waiting on a timer.
/// </summary>
public sealed class WorkerLoopTests
{
    [Fact]
    public async Task CommentModeration_RunsAtStartAndAgainEveryThirtySeconds()
    {
        var queue = new ModerationQueue();
        await using var host = WorkerHost.Start(
            (services, clock) =>
            {
                services.AddSingleton<ICommentModerationQueue>(queue.Port);
                services.AddSingleton(StubRepository<ICommentSpoilerClassifier>.Create((method, _) => throw new NotSupportedException(method.Name)));
                services.AddSingleton<ICommentModerationConfiguration>(new Enabled(true));
                services.AddScoped<ProcessCommentModerationUseCase>();
            },
            (provider, clock) => new CommentModerationWorker(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<ICommentModerationConfiguration>(),
                provider.GetRequiredService<ILogger<CommentModerationWorker>>(),
                clock));

        await host.WaitForTimersAsync(1);
        Assert.Equal(1, queue.Claims);

        host.Clock.Advance(TimeSpan.FromSeconds(29));
        Assert.Equal(1, queue.Claims);
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.WaitForTimersAsync(2);

        Assert.Equal(2, queue.Claims);
        Assert.Empty(host.Errors);
    }

    [Fact]
    public async Task CommentModeration_LogsAFailedCycleAndRetriesIt()
    {
        var queue = new ModerationQueue { FailNextClaim = true };
        await using var host = WorkerHost.Start(
            (services, clock) =>
            {
                services.AddSingleton<ICommentModerationQueue>(queue.Port);
                services.AddSingleton(StubRepository<ICommentSpoilerClassifier>.Create((method, _) => throw new NotSupportedException(method.Name)));
                services.AddSingleton<ICommentModerationConfiguration>(new Enabled(true));
                services.AddScoped<ProcessCommentModerationUseCase>();
            },
            (provider, clock) => new CommentModerationWorker(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<ICommentModerationConfiguration>(),
                provider.GetRequiredService<ILogger<CommentModerationWorker>>(),
                clock));

        await host.WaitForTimersAsync(1);
        Assert.Single(host.Errors);
        Assert.False(host.Worker.ExecuteTask!.IsCompleted);

        host.Clock.Advance(TimeSpan.FromSeconds(30));
        await host.WaitForTimersAsync(2);

        Assert.Equal(2, queue.Claims);
        Assert.Single(host.Errors);
    }

    [Fact]
    public async Task CommentModeration_WhileDisabled_ClaimsNothingAndChecksEveryMinute()
    {
        var queue = new ModerationQueue();
        await using var host = WorkerHost.Start(
            (services, clock) =>
            {
                services.AddSingleton<ICommentModerationQueue>(queue.Port);
                services.AddSingleton<ICommentModerationConfiguration>(new Enabled(false));
            },
            (provider, clock) => new CommentModerationWorker(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<ICommentModerationConfiguration>(),
                provider.GetRequiredService<ILogger<CommentModerationWorker>>(),
                clock));

        await host.WaitForTimersAsync(1);
        host.Clock.Advance(TimeSpan.FromMinutes(1));
        await host.WaitForTimersAsync(2);

        Assert.Equal(0, queue.Claims);
    }

    [Fact]
    public async Task SocialNotifications_WhenIdle_RunAgainAfterFifteenSeconds()
    {
        var outbox = new Outbox { PendingEvents = 0 };
        await using var host = WorkerHost.Start(
            (services, clock) => SocialServices(services, outbox),
            (provider, clock) => new SocialNotificationWorker(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<ILogger<SocialNotificationWorker>>(),
                clock));

        await host.WaitForTimersAsync(1);
        host.Clock.Advance(TimeSpan.FromSeconds(14));
        Assert.Equal(1, outbox.Reservations);

        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.WaitForTimersAsync(2);
        Assert.Equal(2, outbox.Reservations);
        Assert.Empty(host.Errors);
    }

    [Fact]
    public async Task SocialNotifications_LogAFailedCycleAndRetryAfterThirtySeconds()
    {
        var outbox = new Outbox { FailNextReservation = true };
        await using var host = WorkerHost.Start(
            (services, clock) => SocialServices(services, outbox),
            (provider, clock) => new SocialNotificationWorker(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<ILogger<SocialNotificationWorker>>(),
                clock));

        await host.WaitForTimersAsync(1);
        Assert.Single(host.Errors);

        host.Clock.Advance(TimeSpan.FromSeconds(29));
        Assert.Equal(1, outbox.Reservations);
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.WaitForTimersAsync(2);

        Assert.Equal(2, outbox.Reservations);
        Assert.False(host.Worker.ExecuteTask!.IsCompleted);
    }

    [Fact]
    public async Task NotificationDelivery_LogsAFailedCycleAndRetriesAfterThirtySeconds()
    {
        var queue = new DeliveryQueue();
        await using var host = WorkerHost.Start(
            (services, clock) => DeliveryServices(services, queue, enabled: true),
            (provider, clock) => new NotificationDeliveryWorker(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<IPushRegistrationConfiguration>(),
                provider.GetRequiredService<ILogger<NotificationDeliveryWorker>>(),
                clock));

        await host.WaitForTimersAsync(1);
        Assert.Equal(1, queue.Reservations);
        Assert.Single(host.Errors);

        host.Clock.Advance(TimeSpan.FromSeconds(30));
        await host.WaitForTimersAsync(2);

        Assert.Equal(2, queue.Reservations);
        Assert.False(host.Worker.ExecuteTask!.IsCompleted);
    }

    [Fact]
    public async Task NotificationDelivery_WhileDisabled_SendsNothingAndChecksEveryMinute()
    {
        var queue = new DeliveryQueue();
        await using var host = WorkerHost.Start(
            (services, clock) => DeliveryServices(services, queue, enabled: false),
            (provider, clock) => new NotificationDeliveryWorker(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<IPushRegistrationConfiguration>(),
                provider.GetRequiredService<ILogger<NotificationDeliveryWorker>>(),
                clock));

        await host.WaitForTimersAsync(1);
        host.Clock.Advance(TimeSpan.FromSeconds(59));
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.WaitForTimersAsync(2);

        Assert.Equal(0, queue.Reservations);
        Assert.Empty(host.Errors);
    }

    [Fact]
    public async Task AccountPurge_RunsAtStartAndAgainEveryHour_AndLogsFailuresByAccountIdOnly()
    {
        var log = new LifecycleLog();
        var accounts = FakeUserAccountRepository.EverySubjectHasAnAccount();
        var account = accounts.AccountOf(Guid.NewGuid());
        account.ScheduleDeletion(FixedTimeProvider.DefaultNow);
        var cycles = 0;
        await using var host = WorkerHost.Start(
            (services, clock) =>
            {
                services.AddSingleton<IUserAccountRepository>(accounts);
                services.AddSingleton<IAccountDataContributor>(new FakeAccountDataContributor(
                    "users",
                    log,
                    failOnErase: _ => ++cycles == 1 ? new InvalidOperationException("db is down") : null));
                services.AddSingleton<IIdentityAccountRemover>(new FakeIdentityAccountRemover(log));
                services.AddSingleton<IAccountErasureTransaction>(new FakeAccountErasureTransaction(log));
                services.AddScoped<PurgeDeletedAccountsUseCase>();
                ((FakeTimeProvider)clock).SetUtcNow(FixedTimeProvider.DefaultNow.AddDays(15));
            },
            (provider, clock) => new AccountPurgeWorker(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<ILogger<AccountPurgeWorker>>(),
                clock));

        await host.WaitForTimersAsync(1);
        Assert.Single(host.Errors);
        Assert.Contains(account.Id.ToString(), host.Errors[0]);
        Assert.False(account.IsPurged);

        host.Clock.Advance(TimeSpan.FromMinutes(59));
        Assert.False(account.IsPurged);
        host.Clock.Advance(TimeSpan.FromMinutes(1));
        await host.WaitForTimersAsync(2);

        Assert.True(account.IsPurged);
        Assert.Single(host.Errors);
    }

    [Fact]
    public async Task ReportRetention_RunsAtStartAndAgainEveryDay_AndSurvivesAFailedCycle()
    {
        var calls = 0;
        await using var host = WorkerHost.Start(
            (services, clock) =>
            {
                services.AddSingleton<Reelix.Application.Moderation.IReportRepository>(
                    StubRepository<Reelix.Application.Moderation.IReportRepository>.Create((method, _) =>
                    {
                        Assert.Equal("DeleteExpiredAsync", method.Name);
                        return ++calls == 1
                            ? Task.FromException<int>(new InvalidOperationException("db is down"))
                            : Task.FromResult(3);
                    }));
                services.AddScoped<Reelix.Application.Moderation.PurgeExpiredReportsUseCase>();
            },
            (provider, clock) => new Reelix.Api.Moderation.ReportRetentionWorker(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<ILogger<Reelix.Api.Moderation.ReportRetentionWorker>>(),
                clock));

        await host.WaitForTimersAsync(1);
        Assert.Single(host.Errors);
        Assert.Equal(1, calls);

        host.Clock.Advance(TimeSpan.FromHours(23));
        Assert.Equal(1, calls);
        host.Clock.Advance(TimeSpan.FromHours(1));
        await host.WaitForTimersAsync(2);

        Assert.Equal(2, calls);
        Assert.Single(host.Errors);
    }

    [Fact]
    public async Task EveryWorker_StopsWithTheHostWhileWaiting()
    {
        var outbox = new Outbox();
        var host = WorkerHost.Start(
            (services, clock) => SocialServices(services, outbox),
            (provider, clock) => new SocialNotificationWorker(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<ILogger<SocialNotificationWorker>>(),
                clock));
        await host.WaitForTimersAsync(1);

        await host.DisposeAsync();

        Assert.True(host.Worker.ExecuteTask!.IsCompleted);
        Assert.Equal(1, outbox.Reservations);
        Assert.Empty(host.Errors);
    }

    private static void SocialServices(IServiceCollection services, Outbox outbox)
    {
        services.AddSingleton<ISocialEventOutbox>(outbox);
        services.AddSingleton(StubRepository<IFriendships>.Create((method, _) => throw new NotSupportedException(method.Name)));
        services.AddSingleton(StubRepository<INotificationPreferencesStore>.Create((method, _) => throw new NotSupportedException(method.Name)));
        services.AddSingleton(StubRepository<INotificationDeviceLookup>.Create((method, _) => throw new NotSupportedException(method.Name)));
        services.AddScoped<ProcessSocialEventsUseCase>();
    }

    private static void DeliveryServices(IServiceCollection services, DeliveryQueue queue, bool enabled)
    {
        services.AddSingleton<IPushRegistrationConfiguration>(new PushConfiguration(enabled));
        services.AddSingleton<IPushDeliveryQueue>(queue.Port);
        services.AddSingleton(StubRepository<IPushSender>.Create((method, _) => throw new NotSupportedException(method.Name)));
        services.AddSingleton(StubRepository<INotificationDeliveries>.Create((method, _) => throw new NotSupportedException(method.Name)));
        services.AddSingleton(StubRepository<INotificationDeviceLookup>.Create((method, _) => throw new NotSupportedException(method.Name)));
        services.AddSingleton(StubRepository<INotificationsUnitOfWork>.Create((method, _) => throw new NotSupportedException(method.Name)));
        services.AddSingleton(StubRepository<IJitterSource>.Create((method, _) => throw new NotSupportedException(method.Name)));
        services.AddScoped<DeliverPushNotificationsUseCase>();
    }

    private sealed record Enabled(bool IsEnabled) : ICommentModerationConfiguration;

    private sealed record PushConfiguration(bool IsEnabled) : IPushRegistrationConfiguration
    {
        public Guid? ProjectId => Guid.Empty;

        public int MaxAttempts => 5;
    }

    private sealed class ModerationQueue
    {
        private int _claims;

        public ModerationQueue() =>
            Port = StubRepository<ICommentModerationQueue>.Create((method, _) =>
            {
                Assert.Equal(nameof(ICommentModerationQueue.ClaimAsync), method.Name);
                Interlocked.Increment(ref _claims);
                if (FailNextClaim)
                {
                    FailNextClaim = false;
                    throw new InvalidOperationException("Database unavailable.");
                }

                return Task.FromResult<IReadOnlyList<ModerationWorkItem>>([]);
            });

        public ICommentModerationQueue Port { get; }

        public bool FailNextClaim { get; set; }

        public int Claims => Volatile.Read(ref _claims);
    }

    /// <summary>The push queue always fails: the first port the delivery cycle touches.</summary>
    private sealed class DeliveryQueue
    {
        private int _reservations;

        public DeliveryQueue() =>
            Port = StubRepository<IPushDeliveryQueue>.Create((method, _) =>
            {
                Interlocked.Increment(ref _reservations);
                throw new InvalidOperationException("Database unavailable.");
            });

        public IPushDeliveryQueue Port { get; }

        public int Reservations => Volatile.Read(ref _reservations);
    }

    private sealed class Outbox : ISocialEventOutbox
    {
        private int _reservations;

        public int PendingEvents { get; init; }

        public bool FailNextReservation { get; set; }

        public int Reservations => Volatile.Read(ref _reservations);

        public Task<ISocialEventBatch> ReserveAsync(int batchSize, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _reservations);
            if (FailNextReservation)
            {
                FailNextReservation = false;
                throw new InvalidOperationException("Database unavailable.");
            }

            return Task.FromResult<ISocialEventBatch>(new EmptyBatch());
        }

        private sealed class EmptyBatch : ISocialEventBatch
        {
            public IReadOnlyList<SocialEvent> Events => [];

            public void Stage(SocialEventPlan plan, ProcessedNotificationEvent receipt) =>
                throw new NotSupportedException();

            public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    /// <summary>A fake clock that counts the timers created, so a test knows the worker is waiting.</summary>
    private sealed class ObservedClock : FakeTimeProvider
    {
        private int _timers;

        public ObservedClock()
            : base(FixedTimeProvider.DefaultNow)
        {
        }

        public int Timers => Volatile.Read(ref _timers);

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            // Counted only once the timer is registered: a test that sees the count and advances the
            // clock must never race ahead of the timer it is waiting for.
            var timer = base.CreateTimer(callback, state, dueTime, period);
            Interlocked.Increment(ref _timers);
            return timer;
        }
    }

    private sealed class WorkerHost : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;
        private readonly ErrorLog _errors;

        private WorkerHost(ServiceProvider provider, BackgroundService worker, ObservedClock clock, ErrorLog errors)
        {
            _provider = provider;
            Worker = worker;
            Clock = clock;
            _errors = errors;
        }

        public BackgroundService Worker { get; }

        public ObservedClock Clock { get; }

        public IReadOnlyList<string> Errors => _errors.Messages;

        public static WorkerHost Start(
            Action<IServiceCollection, TimeProvider> configure,
            Func<IServiceProvider, TimeProvider, BackgroundService> create)
        {
            var clock = new ObservedClock();
            var errors = new ErrorLog();
            var services = new ServiceCollection();
            services.AddLogging(logging => logging.AddProvider(errors));
            services.AddSingleton<TimeProvider>(clock);
            configure(services, clock);
            var provider = services.BuildServiceProvider();
            var worker = create(provider, clock);
            worker.StartAsync(CancellationToken.None).GetAwaiter().GetResult();
            return new WorkerHost(provider, worker, clock, errors);
        }

        /// <summary>Waits (in real time, bounded) until the worker has armed <paramref name="count"/> timers.</summary>
        public async Task WaitForTimersAsync(int count)
        {
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (Clock.Timers < count && DateTime.UtcNow < deadline)
            {
                await Task.Delay(5);
            }

            Assert.Equal(count, Clock.Timers);
        }

        public async ValueTask DisposeAsync()
        {
            await Worker.StopAsync(CancellationToken.None);
            Worker.Dispose();
            await _provider.DisposeAsync();
        }
    }

    private sealed class ErrorLog : ILoggerProvider
    {
        private readonly List<string> _messages = [];

        public IReadOnlyList<string> Messages
        {
            get
            {
                lock (_messages)
                {
                    return [.. _messages];
                }
            }
        }

        public ILogger CreateLogger(string categoryName) => new Logger(this);

        public void Dispose()
        {
        }

        private sealed class Logger(ErrorLog log) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (logLevel >= LogLevel.Error)
                {
                    lock (log._messages)
                    {
                        log._messages.Add(formatter(state, exception));
                    }
                }
            }
        }
    }
}
