namespace Reelix.Domain.Users;

/// <summary>
/// Consent to share one category of activity with friends. Only activity from the moment the
/// consent was (last) turned on is shared: turning it off and on again starts a new window.
/// </summary>
public sealed record SharingWindow(bool Shared, DateTimeOffset? Since)
{
    public static SharingWindow Closed { get; } = new(false, null);

    /// <summary>The start of the window, or null when nothing is shared.</summary>
    public DateTimeOffset? OpenSince => Shared && Since.HasValue ? Since : null;

    public bool Allows(DateTimeOffset occurredAt) =>
        OpenSince is { } since && occurredAt >= since;
}
