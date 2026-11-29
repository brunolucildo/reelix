using Reelix.Application.Catalog;

namespace Reelix.Application.Ratings;

/// <summary>
/// Validates the target of a rating or comment: a known type and id that exists in the catalog
/// with that type; an episode needs the series it belongs to, and only an episode takes a series.
/// </summary>
public sealed class ReviewTargets(ICatalogTitleExistence catalog)
{
    public async Task ValidateAsync(
        Guid targetId,
        RatingTargetType targetType,
        Guid? seriesId,
        CancellationToken cancellationToken)
    {
        if (targetId == Guid.Empty || !Enum.IsDefined(targetType))
        {
            throw new ArgumentException("Informe um alvo válido.", nameof(targetId));
        }

        if (!await catalog.ExistsAsync(targetId, targetType.ToCatalogType(), cancellationToken))
        {
            throw new CatalogTargetNotFoundException();
        }

        if (targetType == RatingTargetType.Episode)
        {
            if (!seriesId.HasValue || seriesId == Guid.Empty ||
                !await catalog.EpisodeBelongsToSeriesAsync(targetId, seriesId.Value, cancellationToken))
            {
                throw new ArgumentException(
                    "O episódio não pertence à série informada.",
                    nameof(seriesId));
            }
        }
        else if (seriesId is not null)
        {
            throw new ArgumentException(
                "Informe o identificador da série somente para episódios.",
                nameof(seriesId));
        }
    }

    /// <summary>The comment id of an update, delete or reveal must not be empty.</summary>
    public static void RequireComment(Guid commentId)
    {
        if (commentId == Guid.Empty)
        {
            throw new ArgumentException("Informe um comentário válido.", nameof(commentId));
        }
    }
}
