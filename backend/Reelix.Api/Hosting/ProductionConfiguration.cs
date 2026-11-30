namespace Reelix.Api.Hosting;

/// <summary>
/// Fails the start of the <c>Production</c> host when a required setting is missing (spec 0028, R2).
/// The message names the key, never a value.
/// </summary>
public static class ProductionConfiguration
{
    /// <summary>Keys the API cannot work without in production.</summary>
    public static readonly IReadOnlyList<string> RequiredKeys =
    [
        "ConnectionStrings:Reelix",
        "Supabase:Url",
        "Supabase:ServiceRoleKey",
        "Catalog:Tmdb:AccessToken",
        "Catalog:Omdb:ApiKey",
    ];

    public static void Validate(IConfiguration configuration, IHostEnvironment environment)
    {
        if (!environment.IsProduction())
        {
            return;
        }

        foreach (var key in RequiredKeys)
        {
            if (string.IsNullOrWhiteSpace(configuration[key]))
            {
                throw new InvalidOperationException(
                    $"Configure {key} before starting the API in Production " +
                    $"(environment variable {key.Replace(":", "__", StringComparison.Ordinal)}).");
            }
        }
    }

    /// <summary>Optional features that stay off when their settings are missing.</summary>
    public static IReadOnlyList<string> DisabledOptionalFeatures(IConfiguration configuration)
    {
        var disabled = new List<string>();
        if (!configuration.GetValue<bool>("ExpoPush:Enabled"))
        {
            disabled.Add("ExpoPush (remote push is off)");
        }

        if (string.IsNullOrWhiteSpace(configuration["Admin:ApiKey"]))
        {
            disabled.Add("Admin:ApiKey (the administrative moderation routes are off)");
        }

        return disabled;
    }
}
