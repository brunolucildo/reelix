using Reelix.Application.Catalog;

namespace Reelix.Application.Lists;

public sealed record AddWatchlistTitleCommand(Guid SubjectId, Guid TitleId, CatalogContentType ContentType);
