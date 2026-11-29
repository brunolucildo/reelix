namespace Reelix.Application.Lists;

/// <summary>False when the title was already a favorite (idempotent).</summary>
public sealed record AddFavoriteResult(bool Added);
