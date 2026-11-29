namespace Reelix.Application.Lists;

/// <summary>The updated list, or null when the account has no such list.</summary>
public sealed record UpdateCustomListResult(CustomListSummary? List);
