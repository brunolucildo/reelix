namespace Reelix.ArchitectureTests;

/// <summary>
/// Where a type lives, read from its namespace (not its assembly), so the deliberate violations
/// in <c>*.ArchitectureProbes</c> are judged by the same rules as production code.
/// </summary>
public static class Layers
{
    public const string Domain = "Reelix.Domain";
    public const string Application = "Reelix.Application";
    public const string Infrastructure = "Reelix.Infrastructure";
    public const string Api = "Reelix.Api";

    /// <summary>The business modules of ARCHITECTURE.md §4.2 whose data and repositories are private.</summary>
    public static readonly IReadOnlySet<string> Modules = new HashSet<string>
    {
        "Authentication", "Catalog", "Tracking", "Lists", "Ratings", "Social", "Notifications", "Gamification", "Users", "Moderation",
    };

    public static bool IsIn(string @namespace, string layer) =>
        @namespace == layer || @namespace.StartsWith(layer + ".", StringComparison.Ordinal);

    public static bool IsIn(CodeType type, string layer) => IsIn(type.Namespace, layer);

    public static bool IsIn(Dependency dependency, string layer) => IsIn(dependency.Namespace, layer);

    /// <summary>
    /// The module of a namespace: <c>Reelix.{Layer}.{Module}</c>, or
    /// <c>Reelix.Infrastructure.Persistence.{Module}</c>; null for shared code.
    /// </summary>
    public static string? ModuleOf(string @namespace)
    {
        var parts = @namespace.Split('.');
        if (parts.Length < 3 || parts[0] != "Reelix")
        {
            return null;
        }

        var candidate = parts[1] == "Infrastructure" && parts[2] == "Persistence"
            ? parts.ElementAtOrDefault(3)
            : parts[2];
        return candidate is not null && Modules.Contains(candidate) ? candidate : null;
    }
}
