namespace Reelix.Application.Authentication;

public sealed record ExportAccountDataQuery(Guid SubjectId, string? Email);
