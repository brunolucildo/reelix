using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Contracts;

/// <summary>Result of the routes that add a title: false when it was already there.</summary>
public sealed record MutationResult(bool Added);

/// <summary>HTTP contract of a listed title.</summary>
public sealed record TitleListItemResponse(
    Guid TitleId,
    string ContentType,
    string Provider,
    string ExternalId,
    DateTimeOffset? AddedAt,
    int? Position)
{
    public static TitleListItemResponse From(TitleListItem item) =>
        new(item.TitleId, item.ContentType, item.Provider, item.ExternalId, item.AddedAt, item.Position);
}

/// <summary>HTTP contract of a page of titles (favorites, watchlist, titles of a list).</summary>
public sealed record PagedTitleListResponse(
    IReadOnlyList<TitleListItemResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static PagedTitleListResponse From(PagedTitleList page) =>
        new(page.Items.Select(TitleListItemResponse.From).ToArray(), page.Page, page.PageSize, page.TotalCount);
}

/// <summary>HTTP contract of one status of <c>POST /api/v1/title-status</c>.</summary>
public sealed record TitleRelationStatusResponse(Guid TitleId, bool IsFavorite, bool IsInWatchlist)
{
    public static IReadOnlyList<TitleRelationStatusResponse> From(IReadOnlyList<TitleRelationStatus> statuses) =>
        statuses.Select(status => new TitleRelationStatusResponse(
            status.TitleId,
            status.IsFavorite,
            status.IsInWatchlist)).ToArray();
}

/// <summary>HTTP contract of a private list (without its titles).</summary>
public sealed record CustomListSummaryResponse(
    Guid Id,
    string Name,
    string? Description,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int TotalCount)
{
    public static CustomListSummaryResponse From(CustomListSummary list) =>
        new(list.Id, list.Name, list.Description, list.CreatedAt, list.UpdatedAt, list.TotalCount);
}

/// <summary>HTTP contract of <c>GET /api/v1/lists</c>.</summary>
public sealed record PagedCustomListsResponse(
    IReadOnlyList<CustomListSummaryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static PagedCustomListsResponse From(PagedCustomLists page) =>
        new(page.Items.Select(CustomListSummaryResponse.From).ToArray(), page.Page, page.PageSize, page.TotalCount);
}

/// <summary>HTTP contract of <c>GET /api/v1/lists/{listId}</c>.</summary>
public sealed record CustomListDataResponse(
    CustomListSummaryResponse List,
    PagedTitleListResponse Titles)
{
    public static CustomListDataResponse From(CustomListData data) =>
        new(CustomListSummaryResponse.From(data.List), PagedTitleListResponse.From(data.Titles));
}
