namespace Reelix.Application.Users;

/// <summary>The public profile, or null when it is not public or does not exist (404).</summary>
public sealed record GetPublicProfileResult(PublicUserProfileData? Profile);
