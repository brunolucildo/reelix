namespace Reelix.Application.Lists;

/// <summary>False when the title was already in the watchlist (idempotent).</summary>
public sealed record AddWatchlistTitleResult(bool Added);
