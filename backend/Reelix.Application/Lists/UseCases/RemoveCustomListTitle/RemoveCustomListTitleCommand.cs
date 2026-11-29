namespace Reelix.Application.Lists;

public sealed record RemoveCustomListTitleCommand(Guid SubjectId, Guid ListId, Guid TitleId);
