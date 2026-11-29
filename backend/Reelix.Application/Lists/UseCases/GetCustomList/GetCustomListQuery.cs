namespace Reelix.Application.Lists;

public sealed record GetCustomListQuery(Guid SubjectId, Guid ListId, int Page, int PageSize);
