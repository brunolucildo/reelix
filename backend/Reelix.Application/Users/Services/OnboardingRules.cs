using Reelix.Application.Catalog;

namespace Reelix.Application.Users;

/// <summary>
/// The onboarding validations, in the order and with the messages the flow always had: a step in
/// progress (not <see cref="OnboardingStep.Completed"/>), at most 20 genres and 10 favorites per
/// kind without repetition, genres from the TMDB list and favorites present in the catalog.
/// </summary>
public sealed class OnboardingRules(ICatalogGenres catalogGenres, ICatalogTitleExistence catalog)
{
    public static void ValidateShape(OnboardingProgress progress)
    {
        if (!Enum.IsDefined(progress.CurrentStep) || progress.CurrentStep == OnboardingStep.Completed)
        {
            throw new ArgumentException("Informe uma etapa válida do onboarding em andamento.", "progress");
        }

        ValidateSelection(progress.MovieGenreIds, 20, "gêneros de filmes");
        ValidateSelection(progress.SeriesGenreIds, 20, "gêneros de séries");
        ValidateSelection(progress.FavoriteMovieIds, 10, "filmes favoritos");
        ValidateSelection(progress.FavoriteSeriesIds, 10, "séries favoritas");
    }

    public async Task ValidateCatalogAsync(OnboardingProgress progress, CancellationToken cancellationToken)
    {
        await ValidateGenresAsync(progress.MovieGenreIds, CatalogContentType.Movie, cancellationToken);
        await ValidateGenresAsync(progress.SeriesGenreIds, CatalogContentType.Series, cancellationToken);
        if (!await catalog.AllExistAsync(progress.FavoriteMovieIds, CatalogReferenceType.Movie, cancellationToken))
        {
            throw new ArgumentException("Um ou mais filmes favoritos não estão no catálogo.");
        }

        if (!await catalog.AllExistAsync(progress.FavoriteSeriesIds, CatalogReferenceType.Series, cancellationToken))
        {
            throw new ArgumentException("Uma ou mais séries favoritas não estão no catálogo.");
        }
    }

    private async Task ValidateGenresAsync(
        IReadOnlyCollection<int> selectedGenreIds,
        CatalogContentType contentType,
        CancellationToken cancellationToken)
    {
        if (selectedGenreIds.Count == 0)
        {
            return;
        }

        var validIds = await catalogGenres.GetGenresAsync(
            CatalogDefaults.Provider,
            contentType,
            CatalogDefaults.Language,
            cancellationToken);
        if (selectedGenreIds.Any(id => validIds.All(genre => genre.Id != id)))
        {
            throw new ArgumentException(contentType == CatalogContentType.Movie
                ? "Um ou mais gêneros de filmes são inválidos."
                : "Um ou mais gêneros de séries são inválidos.");
        }
    }

    private static void ValidateSelection<T>(IReadOnlyCollection<T> items, int maximum, string name)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count > maximum || items.Distinct().Count() != items.Count)
        {
            throw new ArgumentException($"Selecione no máximo {maximum} {name}, sem repetições.");
        }
    }
}
