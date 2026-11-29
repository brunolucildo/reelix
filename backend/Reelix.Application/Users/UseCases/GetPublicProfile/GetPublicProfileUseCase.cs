namespace Reelix.Application.Users;

/// <summary><c>GET /profile/{accountId}</c>: a public profile; its favorites only when they are public too.</summary>
public sealed class GetPublicProfileUseCase(
    IUserProfileRepository profiles,
    IUserPreferencesRepository preferences)
{
    public async Task<GetPublicProfileResult> ExecuteAsync(GetPublicProfileQuery query, CancellationToken cancellationToken)
    {
        var profile = await profiles.GetPublicAsync(query.AccountId, cancellationToken);
        if (profile is null)
        {
            return new GetPublicProfileResult(null);
        }

        var saved = profile.FavoritesArePublic
            ? await preferences.GetExistingAsync(query.AccountId, cancellationToken)
            : null;
        return new GetPublicProfileResult(new PublicUserProfileData(
            profile.DisplayName,
            profile.Biography,
            null,
            saved?.FavoriteMovieIds ?? [],
            saved?.FavoriteSeriesIds ?? [],
            profile.AvatarKey));
    }
}
