using Microsoft.AspNetCore.Hosting;

namespace Reelix.UnitTests.Support;

/// <summary>
/// The settings every test host needs before <c>Program</c> reads them (CORS origin, Supabase URL
/// and a connection string). <c>UseSetting</c> reaches the minimal-hosting builder before
/// <c>Program</c> runs, so no test touches the process environment (spec 0021, R7).
/// </summary>
public static class TestHostSettings
{
    public const string SupabaseUrl = "https://reelix-test.supabase.co";

    /// <summary>The administrative key of the test host (spec 0030); the routes exist only when it is set.</summary>
    public const string AdminApiKey = "test-admin-key-0123456789abcdef0123456789abcdef";

    public static void Apply(IWebHostBuilder builder, string? connectionString = null)
    {
        builder.UseSetting("Cors:AllowedOrigins:0", "http://localhost:8081");
        builder.UseSetting("Supabase:Url", SupabaseUrl);
        builder.UseSetting("Admin:ApiKey", AdminApiKey);
        builder.UseSetting(
            "ConnectionStrings:Reelix",
            connectionString ?? "Host=localhost;Database=reelix_test;Username=test;Password=test");
    }
}
