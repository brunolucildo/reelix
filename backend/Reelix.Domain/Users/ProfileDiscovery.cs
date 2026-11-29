using System.Linq.Expressions;

namespace Reelix.Domain.Users;

/// <summary>
/// Who can find a profile: a public profile, or one whose owner opted into being discoverable.
/// The expression is applied by the database query (search pages by it); the method answers the
/// same question for a profile already loaded.
/// </summary>
public static class ProfileDiscovery
{
    public static Expression<Func<UserProfile, bool>> IsDiscoverable { get; } =
        profile => profile.ProfileIsPublic || profile.IsDiscoverable;

    public static bool Allows(bool profileIsPublic, bool isDiscoverable) =>
        profileIsPublic || isDiscoverable;

    /// <summary>
    /// A profile is visible to a viewer when it is discoverable, when the viewer owns it, or while
    /// the two accounts have a pending or accepted relationship.
    /// </summary>
    public static bool IsVisibleTo(
        bool profileIsPublic,
        bool isDiscoverable,
        bool viewerIsOwner,
        bool hasActiveRelationship) =>
        Allows(profileIsPublic, isDiscoverable) || viewerIsOwner || hasActiveRelationship;
}
