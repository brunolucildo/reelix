namespace Reelix.Application.Lists;

public sealed record DeleteCustomListCommand(Guid SubjectId, Guid ListId);
