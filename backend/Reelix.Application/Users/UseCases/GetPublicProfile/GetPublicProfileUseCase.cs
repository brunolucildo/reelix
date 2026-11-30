using Reelix.Application.Authentication;
using Reelix.Application.Moderation;

namespace Reelix.Application.Users;

/// <summary>
/// <c>GET /profile/{accountId}</c>: a public profile; its favorites only when they are public too. A person
/// blocked in either direction is "not found" (spec 0030, R8).
/// </summary>
public sealed class GetPublicProfileUseCase(
    IUserProfileRepository profiles,
    IUserPreferencesRepository preferences,
    IUserAccountRepository accounts,
    IBlockDirectory blocks)
{
    public async Task<GetPublicProfileResult> ExecuteAsync(GetPublicProfileQuery query, CancellationToken cancellationToken)
    {
        var viewer = await accounts.FindAsync(query.SubjectId, cancellationToken);
        if (viewer is not null &&
            (await blocks.GetBlockedWithAsync(viewer.Id, cancellationToken)).Contains(query.AccountId))
        {
            // Blocked in either direction: the same "not found" as a profile that is not public (spec 0030, R8).
            return new GetPublicProfileResult(null);
        }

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
