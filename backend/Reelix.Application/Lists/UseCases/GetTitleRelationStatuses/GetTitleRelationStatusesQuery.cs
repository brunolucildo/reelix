namespace Reelix.Application.Lists;

public sealed record GetTitleRelationStatusesQuery(Guid SubjectId, IReadOnlyCollection<Guid> TitleIds);
