namespace Reelix.Application.Lists;

/// <summary>A favorite title with its stored content type (<c>Movie</c> or <c>Series</c>).</summary>
public sealed record FavoriteTitleEntry(Guid TitleId, string ContentType);

/// <summary>
/// Port exposed by Lists to Social: the favorites of an account, ordered by content type and then
/// title id. Whether they may be shown is decided by the caller.
/// </summary>
public interface ISharedFavoritesReader
{
    Task<IReadOnlyList<FavoriteTitleEntry>> GetFavoritesAsync(
        Guid accountId,
        int limit,
        CancellationToken cancellationToken);
}
