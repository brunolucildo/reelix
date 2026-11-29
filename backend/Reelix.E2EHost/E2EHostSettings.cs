namespace Reelix.E2EHost;

/// <summary>
/// What the E2E host listens on and trusts. <c>--urls</c> comes from the command line; the
/// Supabase URL and JWT secret come from <c>Supabase__Url</c> and <c>Supabase__JwtSecret</c>
/// (test values, never a real project), with local defaults.
/// </summary>
public sealed record E2EHostSettings(string Urls, string SupabaseUrl, string JwtSecret, string AllowedOrigin, string ConnectionString)
{
    public const string DefaultUrls = "http://127.0.0.1:5135";
    public const string DefaultSupabaseUrl = "http://127.0.0.1:54321";
    public const string DefaultJwtSecret = "reelix-e2e-only-jwt-secret-not-for-any-real-project";
    public const string DefaultAllowedOrigin = "http://localhost:8081";

    public static E2EHostSettings FromEnvironment(string[] args, string connectionString)
    {
        var urls = ValueAfter(args, "--urls") ?? DefaultUrls;
        var supabaseUrl = Environment.GetEnvironmentVariable("Supabase__Url") ?? DefaultSupabaseUrl;
        var secret = Environment.GetEnvironmentVariable("Supabase__JwtSecret") ?? DefaultJwtSecret;
        var origin = Environment.GetEnvironmentVariable("E2E__AllowedOrigin") ?? DefaultAllowedOrigin;

        if (!Uri.TryCreate(supabaseUrl, UriKind.Absolute, out var supabase) || !supabase.IsLoopback)
        {
            throw new InvalidOperationException("Supabase__Url must be a local address for the E2E host.");
        }

        return new E2EHostSettings(urls, supabaseUrl, secret, origin, connectionString);
    }

    private static string? ValueAfter(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
