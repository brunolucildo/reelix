namespace Reelix.ArchitectureTests;

/// <summary>
/// The module map of ARCHITECTURE.md §4.2: which module owns each table (<c>DbSet</c>), and the
/// exceptions that are contracts rather than debt. A new <c>DbSet</c> without an owner fails
/// <c>EveryTable_HasAnOwnerModule</c>, so the map cannot fall behind the model.
/// </summary>
public static class Boundaries
{
    public static readonly IReadOnlyDictionary<string, string[]> TableOwners = new Dictionary<string, string[]>
    {
        ["UserAccounts"] = ["Authentication"],
        ["ExternalCatalogReferences"] = ["Catalog"],
        ["CatalogReferenceGenres"] = ["Catalog"],
        ["CatalogEpisodeSeries"] = ["Catalog"],
        ["UserProfiles"] = ["Users"],
        ["UserPreferences"] = ["Users"],
        ["UserGenrePreferences"] = ["Users"],
        // E2: user_favorite_titles is shared by Users (UserPreferences aggregate) and Lists.
        ["UserFavoriteTitles"] = ["Users", "Lists"],
        ["UserWatchlistTitles"] = ["Lists"],
        ["UserCustomLists"] = ["Lists"],
        ["UserCustomListTitles"] = ["Lists"],
        ["TrackingRecords"] = ["Tracking"],
        ["UserRatings"] = ["Ratings"],
        ["UserComments"] = ["Ratings"],
        ["FriendRelationships"] = ["Social"],
        ["SocialEvents"] = ["Social"],
        ["NotificationPreferences"] = ["Notifications"],
        ["NotificationDevices"] = ["Notifications"],
        ["UserNotifications"] = ["Notifications"],
        ["NotificationDeliveries"] = ["Notifications"],
        ["ProcessedNotificationEvents"] = ["Notifications"],
        ["AchievementDefinitions"] = ["Gamification"],
        ["UserAchievements"] = ["Gamification"],
        ["GamificationPreferences"] = ["Gamification"],
        ["Reports"] = ["Moderation"],
        ["Blocks"] = ["Moderation"],
    };

    /// <summary>
    /// Accepted, permanent crossings (not the temporary allowlist): each is a published contract
    /// with its ADR. E1: Notifications reads the social_events outbox of Social (ADR 0007).
    /// </summary>
    public static readonly IReadOnlyList<(string Module, string Table, string Reason)> Exceptions =
    [
        ("Notifications", "SocialEvents", "E1: the social_events outbox is Social's published contract to Notifications (ADR 0007)"),
    ];

    /// <summary>Repository ports a module exposes on purpose (the rest are private to their module).</summary>
    public static readonly IReadOnlySet<string> ExposedRepositories = new HashSet<string>
    {
        "Reelix.Application.Authentication.IUserAccountRepository",
    };

    public static bool MayRead(string module, string table) =>
        TableOwners.TryGetValue(table, out var owners) &&
        (owners.Contains(module) || Exceptions.Any(exception => exception.Module == module && exception.Table == table));
}
