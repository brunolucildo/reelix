namespace Reelix.Infrastructure.Authentication;

/// <summary>
/// The server-side access to Supabase Auth's admin API (spec 0027, R11). The service role key is a
/// secret: it lives only in the server configuration (User Secrets or the secret manager), is never
/// sent to the app and is never logged.
/// </summary>
public sealed class SupabaseAdminOptions
{
    public const string SectionName = "Supabase";

    public string? Url { get; set; }

    public string? ServiceRoleKey { get; set; }
}
