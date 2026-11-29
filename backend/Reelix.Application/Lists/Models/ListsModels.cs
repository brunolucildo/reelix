using Reelix.Application.Catalog;

namespace Reelix.Application.Lists;

public sealed record TitleListItem(
    Guid TitleId,
    string ContentType,
    string Provider,
    string ExternalId,
    DateTimeOffset? AddedAt,
    int? Position);

public sealed record PagedTitleList(
    IReadOnlyList<TitleListItem> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static PagedTitleList Empty(int page, int pageSize) => new([], page, pageSize, 0);
}

public sealed record TitleRelationStatus(
    Guid TitleId,
    bool IsFavorite,
    bool IsInWatchlist);

public sealed record CustomListSummary(
    Guid Id,
    string Name,
    string? Description,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int TotalCount);

public sealed record PagedCustomLists(
    IReadOnlyList<CustomListSummary> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static PagedCustomLists Empty(int page, int pageSize) => new([], page, pageSize, 0);
}

public sealed record CustomListData(
    CustomListSummary List,
    PagedTitleList Titles);

/// <summary>Name and description of a private list, as the account wants them.</summary>
public sealed record CustomListDraft(string Name, string? Description);

public enum ListItemAddResult
{
    Added,
    AlreadyExists,
    ListNotFound,
}

public enum ListReorderResult
{
    Updated,
    ListNotFound,
    TitlesChanged,
}

/// <summary>The content type of a listed title, as stored (<c>movie</c>, <c>series</c>) and as the catalog checks it.</summary>
public static class ListedContentType
{
    public static string ToValue(CatalogContentType contentType) =>
        contentType switch
        {
            CatalogContentType.Movie => "movie",
            CatalogContentType.Series => "series",
            _ => throw new ArgumentException("Informe um tipo de conteúdo válido.", nameof(contentType)),
        };

    public static CatalogReferenceType ToReferenceType(string value) =>
        value == "movie" ? CatalogReferenceType.Movie : CatalogReferenceType.Series;
}
