using Reelix.Application.Catalog;

namespace Reelix.Application.Lists;

public sealed record AddFavoriteCommand(Guid SubjectId, Guid TitleId, CatalogContentType ContentType);
