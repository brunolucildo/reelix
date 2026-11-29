using Reelix.Application.Catalog;

namespace Reelix.Application.Tracking;

public sealed record GetSeasonProgressQuery(
    Guid SubjectId,
    Guid SeriesId,
    int SeasonNumber,
    CatalogProvider Provider);
