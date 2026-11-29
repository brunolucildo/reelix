using Reelix.Application.Authentication;

namespace Reelix.Application.Users;

/// <summary><c>PUT /profile</c>: updates the caller's profile; turning a sharing consent on opens a new window.</summary>
public sealed class UpdateOwnProfileUseCase(
    IUserAccountRepository accounts,
    IUserProfileRepository profiles,
    TimeProvider clock)
{
    public async Task<UpdateOwnProfileResult> ExecuteAsync(
        UpdateOwnProfileCommand command,
        CancellationToken cancellationToken)
    {
        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        var profile = await profiles.GetOrCreateAsync(account.Id, cancellationToken);
        if (command.AvatarKey is not null)
        {
            profile.SetAvatar(command.AvatarKey);
        }

        profile.Update(
            command.DisplayName,
            command.Biography,
            command.ProfileIsPublic,
            command.FavoritesArePublic,
            command.WatchHistoryIsPublic,
            clock.GetUtcNow(),
            command.IsDiscoverable ?? profile.IsDiscoverable,
            command.WatchHistorySharedWithFriends ?? profile.WatchHistorySharedWithFriends,
            command.FavoritesSharedWithFriends ?? profile.FavoritesSharedWithFriends,
            command.RatingsSharedWithFriends ?? profile.RatingsSharedWithFriends);
        await profiles.SaveAsync(profile, cancellationToken);
        return new UpdateOwnProfileResult(profile.ToData());
    }
}
