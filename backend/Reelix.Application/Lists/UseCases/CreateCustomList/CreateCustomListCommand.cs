namespace Reelix.Application.Lists;

public sealed record CreateCustomListCommand(Guid SubjectId, CustomListDraft List);
