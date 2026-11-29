using Reelix.Api.Authentication;
using Reelix.Api.Users.Contracts;
using Reelix.Application.Users;

namespace Reelix.Api.Users.Handlers;

/// <summary>Handler of <c>PUT /api/v1/profile</c>.</summary>
internal static class UpdateOwnProfileHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        UpdateOwnProfileUseCase useCase,
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new UpdateOwnProfileCommand(
                subjectId,
                request.DisplayName,
                request.Biography,
                request.ProfileIsPublic,
                request.FavoritesArePublic,
                request.WatchHistoryIsPublic,
                request.IsDiscoverable,
                request.WatchHistorySharedWithFriends,
                request.FavoritesSharedWithFriends,
                request.RatingsSharedWithFriends,
                request.AvatarKey),
            cancellationToken);
        return Results.Ok(UserProfileResponse.From(result.Profile));
    }
}
