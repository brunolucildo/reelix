using Reelix.Application.Catalog;

namespace Reelix.Api.Lists.Contracts;

/// <summary>Body of the routes that add a title (favorites, watchlist, private list).</summary>
public sealed record TitleMutationRequest(CatalogContentType ContentType);

/// <summary>Body of <c>PUT /api/v1/lists/{listId}/titles/order</c>.</summary>
public sealed record ReorderTitlesRequest(IReadOnlyList<Guid> TitleIds);

/// <summary>Body of <c>POST /api/v1/title-status</c>.</summary>
public sealed record TitleStatusRequest(IReadOnlyList<Guid> TitleIds);

/// <summary>Body of <c>POST /api/v1/lists</c>.</summary>
public sealed record CreateCustomListRequest(string Name, string? Description);

/// <summary>Body of <c>PUT /api/v1/lists/{listId}</c>.</summary>
public sealed record UpdateCustomListRequest(string Name, string? Description);
