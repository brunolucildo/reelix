using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Reelix.Domain.Catalog;
using Reelix.Domain.Notifications;
using Reelix.Application.Authentication;
using Reelix.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Reelix.UnitTests.Common;

using Reelix.TestSupport;

namespace Reelix.UnitTests.Support;

public sealed class PostgresAuthorizationFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("reelix_integration")
        .WithUsername("reelix_test")
        .WithPassword("reelix_test")
        .Build();

    public PostgresAuthorizationApiFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _database.StartAsync();

        var options = new DbContextOptionsBuilder<ReelixDbContext>()
            .UseNpgsql(_database.GetConnectionString())
            .Options;
        await using (var dbContext = new ReelixDbContext(options))
        {
            await dbContext.Database.MigrateAsync();
        }

        Factory = new PostgresAuthorizationApiFactory(_database.GetConnectionString());
    }

    public async Task DisposeAsync()
    {
        Factory?.Dispose();
        await _database.DisposeAsync();
    }

    public async Task<Guid> CreateMovieReferenceAsync()
    {
        var options = new DbContextOptionsBuilder<ReelixDbContext>()
            .UseNpgsql(_database.GetConnectionString())
            .Options;
        await using var dbContext = new ReelixDbContext(options);
        var reference = ExternalCatalogReference.Create(
            "tmdb",
            Guid.NewGuid().ToString("N"),
            "movie", FixedTimeProvider.DefaultNow);
        dbContext.ExternalCatalogReferences.Add(reference);
        await dbContext.SaveChangesAsync();
        return reference.Id;
    }

    public async Task<Guid> CreateNotificationAsync(Guid accountId)
    {
        var options = new DbContextOptionsBuilder<ReelixDbContext>()
            .UseNpgsql(_database.GetConnectionString())
            .Options;
        await using var dbContext = new ReelixDbContext(options);
        var notification = UserNotification.Create(
            accountId,
            NotificationCategory.Social,
            Guid.NewGuid().ToString("N"),
            "Solicitação social",
            "Uma solicitação foi recebida.",
            "/social", FixedTimeProvider.DefaultNow);
        dbContext.UserNotifications.Add(notification);
        await dbContext.SaveChangesAsync();
        return notification.Id;
    }
}

public sealed class PostgresAuthorizationApiFactory : WebApplicationFactory<Program>
{
    private readonly TestJwt _jwt = TestJwt.Rsa();
    private readonly string _connectionString;

    /// <summary>Stands in for Supabase's admin API: no test ever reaches the real service (spec 0027).</summary>
    public FakeIdentityAccountRemover IdentityRemover { get; } = new(new LifecycleLog());

    public PostgresAuthorizationApiFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        TestHostSettings.Apply(builder, _connectionString);
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Supabase:Url"] = "https://reelix-test.supabase.co",
                ["Supabase:JwtSecret"] = string.Empty,
                ["ConnectionStrings:Reelix"] = _connectionString,
            }));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<ReelixDbContext>>();
            services.RemoveAll<ReelixDbContext>();
            services.AddDbContext<ReelixDbContext>(options => options.UseNpgsql(_connectionString));
            services.RemoveAll<IIdentityAccountRemover>();
            services.AddSingleton<IIdentityAccountRemover>(IdentityRemover);
            services.PostConfigure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme,
                _jwt.ApplyTo);
        });
    }

    public string CreateToken(Guid subject) => _jwt.Create(subject);

    /// <summary>A valid token with an <c>iat</c> claim: the instant of the sign-in it stands for.</summary>
    public string CreateToken(Guid subject, DateTimeOffset issuedAt) => _jwt.Create(subject, issuedAt);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _jwt.Dispose();
        }
    }
}
