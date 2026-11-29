namespace Reelix.Application.Lists;

public sealed record GetFavoritesQuery(Guid SubjectId, int Page, int PageSize);
