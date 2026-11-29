using System.Runtime.InteropServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Reelix.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Reelix.E2EHost;

/// <summary>
/// <c>dotnet run --project backend/Reelix.E2EHost --urls http://127.0.0.1:5135</c>: starts a fresh
/// PostgreSQL 17 container, applies the migrations, serves the API until Ctrl+C or SIGTERM, then
/// removes the container. Every run starts from an empty database.
/// </summary>
public static class E2EHostEntry
{
    public static async Task<int> Main(string[] args)
    {
        using var stopping = new CancellationTokenSource();

        // Hold SIGINT/SIGTERM until Main has stopped the API and removed the container.
        void Stop(PosixSignalContext context)
        {
            context.Cancel = true;
            stopping.Cancel();
        }

        using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, Stop);
        using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop);

        await using var database = new PostgreSqlBuilder("postgres:17-alpine")
            .WithDatabase("reelix_e2e")
            .WithUsername("reelix_e2e")
            .WithPassword("reelix_e2e")
            .Build();
        try
        {
            await database.StartAsync(stopping.Token);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await Console.Error.WriteLineAsync($"The E2E host needs Docker to start PostgreSQL: {exception.Message}");
            return 1;
        }

        var settings = E2EHostSettings.FromEnvironment(args, database.GetConnectionString());
        await using (var dbContext = new ReelixDbContext(
            new DbContextOptionsBuilder<ReelixDbContext>().UseNpgsql(settings.ConnectionString).Options))
        {
            await dbContext.Database.MigrateAsync(stopping.Token);
        }

        Environment.SetEnvironmentVariable("ASPNETCORE_TEST_CONTENTROOT_REELIX_API", FindApiContentRoot());
        using var factory = new E2EApiFactory(settings);
        factory.UseKestrel();
        factory.StartServer();
        EnsureContainerDatabase(factory, settings.ConnectionString);

        Console.WriteLine($"Reelix E2E host ready on {settings.Urls} ({E2EApiFactory.ReadyPath}). Ctrl+C stops it.");
        try
        {
            await Task.Delay(Timeout.Infinite, stopping.Token);
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Stopping the E2E host and removing its database.");
        }

        return 0;
    }

    /// <summary>
    /// The API project folder (appsettings and wwwroot), found by walking up from this binary. The
    /// factory cannot guess it because the projects live under <c>backend/</c>, not the solution root.
    /// </summary>
    private static string FindApiContentRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "backend", "Reelix.Api");
            if (File.Exists(Path.Combine(candidate, "Reelix.Api.csproj")))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("Run the E2E host from the Reelix repository (backend/Reelix.Api not found).");
    }

    /// <summary>Refuses to serve if the API would talk to any database other than the container's.</summary>
    private static void EnsureContainerDatabase(E2EApiFactory factory, string expected)
    {
        using var scope = factory.Services.CreateScope();
        var actual = scope.ServiceProvider.GetRequiredService<ReelixDbContext>().Database.GetConnectionString();
        if (!string.Equals(actual, expected, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The E2E host refuses to start: the API is not using the test container database.");
        }
    }
}
