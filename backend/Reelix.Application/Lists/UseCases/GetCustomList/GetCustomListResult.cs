namespace Reelix.Application.Lists;

/// <summary>The list, or null when the account has no such list.</summary>
public sealed record GetCustomListResult(CustomListData? List);
