namespace Reelix.Domain.Users;

/// <summary>
/// The name other people see for an account. A profile without a display name (a stored name is
/// never blank: the profile trims it to null) is shown as the anonymous name.
/// </summary>
public static class DisplayNamePolicy
{
    public const string Anonymous = "Usuário Reelix";

    /// <summary>The display name, or <see cref="Anonymous"/> when the account has none.</summary>
    public static string Shown(string? displayName) =>
        string.IsNullOrWhiteSpace(displayName) ? Anonymous : displayName;
}
