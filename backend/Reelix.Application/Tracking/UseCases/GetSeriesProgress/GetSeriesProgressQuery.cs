using Reelix.Application.Catalog;

namespace Reelix.Application.Tracking;

public sealed record GetSeriesProgressQuery(
    Guid SubjectId,
    Guid SeriesId,
    CatalogProvider Provider = CatalogDefaults.Provider);
