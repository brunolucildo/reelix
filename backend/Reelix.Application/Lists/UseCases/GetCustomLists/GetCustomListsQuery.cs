namespace Reelix.Application.Lists;

public sealed record GetCustomListsQuery(Guid SubjectId, int Page, int PageSize);
