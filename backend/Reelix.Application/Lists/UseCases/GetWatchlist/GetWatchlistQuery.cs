namespace Reelix.Application.Lists;

public sealed record GetWatchlistQuery(Guid SubjectId, int Page, int PageSize, bool OldestFirst);
