namespace Reelix.Application.Lists;

/// <summary>False when the account has no such list.</summary>
public sealed record RemoveCustomListTitleResult(bool ListExists);
