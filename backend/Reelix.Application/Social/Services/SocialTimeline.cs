using Reelix.Application.Catalog;
using Reelix.Application.Common;
using Reelix.Application.Ratings;
using Reelix.Application.Tracking;
using Reelix.Application.Users;
using Reelix.Domain.Users;

namespace Reelix.Application.Social;

/// <summary>
/// The friends' activity feed. Each friend shares watch history and public ratings only from the
/// start of the consent window (<see cref="SharingWindow"/>); Tracking and Ratings return their
/// part from those windows, newest first, and the merge keeps the order of the single query it
/// replaced: <c>(occurred at desc, id desc)</c> with ids in PostgreSQL order.
/// </summary>
public sealed class SocialTimeline(
    IFriendDirectory friends,
    IUserProfileDirectory profiles,
    ITrackingActivityReader tracking,
    IRatingActivityReader ratings,
    ICatalogReferenceReader catalog)
{
    public const int PageSize = 20;

    public async Task<SocialActivityPage> GetPageAsync(
        Guid viewerAccountId,
        SocialCursor? cursor,
        Guid? actorAccountId,
        CancellationToken cancellationToken)
    {
        var friendIds = (await friends.GetAcceptedFriendIdsAsync(viewerAccountId, cancellationToken))
            .Where(friendId => !actorAccountId.HasValue || friendId == actorAccountId.Value)
            .ToArray();
        var cards = await profiles.GetCardsAsync(friendIds, cancellationToken);
        var before = cursor is null ? null : new TimelinePosition(cursor.OccurredAt, cursor.Id);
        var limit = PageSize + 1;
        var watched = await tracking.GetActivitiesAsync(
            Windows(cards.Values, card => card.WatchHistory),
            before,
            limit,
            cancellationToken);
        var rated = await ratings.GetActivitiesAsync(
            Windows(cards.Values, card => card.Ratings),
            before,
            limit,
            cancellationToken);
        var merged = watched
            .Select(item => new Entry(
                item.Id,
                item.AccountId,
                item.IsMovie ? "movieWatched" : "episodeWatched",
                item.TargetId,
                item.IsMovie ? "movie" : "episode",
                item.OccurredAt))
            .Concat(rated.Select(item => new Entry(
                item.Id,
                item.AccountId,
                "ratingUpdated",
                item.TargetId,
                item.TargetType,
                item.OccurredAt)))
            .Order(Comparer<Entry>.Create((left, right) =>
                TimelinePosition.NewestFirst(left.OccurredAt, left.Id, right.OccurredAt, right.Id)))
            .Take(limit)
            .ToArray();
        var references = await catalog.GetReferencesAsync(
            merged.Select(entry => entry.TargetId).Distinct().ToArray(),
            cancellationToken);
        var page = merged
            .Take(PageSize)
            .Select(entry =>
            {
                var card = cards[entry.ActorAccountId];
                var reference = references[entry.TargetId];
                return new SocialActivity(
                    entry.Id,
                    entry.ActorAccountId,
                    DisplayNamePolicy.Shown(card.DisplayName),
                    entry.ActivityType,
                    entry.TargetId,
                    entry.TargetType,
                    reference.Provider,
                    reference.ExternalId,
                    entry.OccurredAt,
                    card.AvatarKey);
            })
            .ToArray();
        return new SocialActivityPage(
            page,
            merged.Length > PageSize && page.Length > 0
                ? SocialCursors.Encode(page[^1].OccurredAt, page[^1].Id)
                : null);
    }

    private static ActivityWindow[] Windows(
        IEnumerable<ProfileCard> cards,
        Func<ProfileCard, SharingWindow> window) =>
        cards
            .Where(card => window(card).OpenSince.HasValue)
            .Select(card => new ActivityWindow(card.AccountId, window(card).OpenSince!.Value))
            .ToArray();

    private sealed record Entry(
        Guid Id,
        Guid ActorAccountId,
        string ActivityType,
        Guid TargetId,
        string TargetType,
        DateTimeOffset OccurredAt);
}
