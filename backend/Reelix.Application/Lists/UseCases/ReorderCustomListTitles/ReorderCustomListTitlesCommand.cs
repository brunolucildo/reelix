namespace Reelix.Application.Lists;

public sealed record ReorderCustomListTitlesCommand(Guid SubjectId, Guid ListId, IReadOnlyList<Guid> TitleIds);
