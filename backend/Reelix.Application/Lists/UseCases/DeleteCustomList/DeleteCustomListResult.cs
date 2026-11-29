namespace Reelix.Application.Lists;

/// <summary>True when a list was deleted (the route answers 204 either way).</summary>
public sealed record DeleteCustomListResult(bool Deleted);
