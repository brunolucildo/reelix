using Reelix.Application.Catalog;

namespace Reelix.Application.Lists;

public sealed record AddCustomListTitleCommand(
    Guid SubjectId,
    Guid ListId,
    Guid TitleId,
    CatalogContentType ContentType);
