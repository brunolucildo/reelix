namespace Reelix.Application.Lists;

public sealed record UpdateCustomListCommand(Guid SubjectId, Guid ListId, CustomListDraft List);
