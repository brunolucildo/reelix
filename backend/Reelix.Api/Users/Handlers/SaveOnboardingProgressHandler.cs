using Reelix.Api.Authentication;
using Reelix.Api.Users.Contracts;
using Reelix.Application.Users;

namespace Reelix.Api.Users.Handlers;

/// <summary>Handler of <c>PUT /api/v1/onboarding/progress</c>.</summary>
internal static class SaveOnboardingProgressHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        SaveOnboardingProgressUseCase useCase,
        SaveOnboardingProgressRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new SaveOnboardingProgressCommand(
                subjectId,
                new OnboardingProgress(
                    request.CurrentStep,
                    request.MovieGenreIds,
                    request.SeriesGenreIds,
                    request.FavoriteMovieIds,
                    request.FavoriteSeriesIds)),
            cancellationToken);
        return Results.Ok(OnboardingPreferencesResponse.From(result.Preferences));
    }
}
