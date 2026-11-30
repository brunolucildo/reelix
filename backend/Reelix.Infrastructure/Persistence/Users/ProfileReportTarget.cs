using Microsoft.EntityFrameworkCore;
using Reelix.Application.Moderation;
using Reelix.Application.Social;
using Reelix.Application.Users;
using Reelix.Domain.Moderation;
using Reelix.Domain.Users;

namespace Reelix.Infrastructure.Persistence.Users;

/// <summary>
/// Users' side of the reports on profiles (spec 0030): the name, biography and avatar of a profile the
/// reporter can see (<see cref="ProfileDiscovery"/>, or an accepted friend) and does not own. The target
/// id is the profile owner's account id. Hiding it resets those fields and hides the profile from view.
/// </summary>
public sealed class ProfileReportTarget(
    ReelixDbContext dbContext,
    IUserProfileDirectory profiles,
    IFriendDirectory friends) : IReportTargetReader, IReportedContentModerator
{
    public ReportTargetType TargetType => ReportTargetType.Profile;

    public async Task<ReportableContent?> FindVisibleToAsync(
        Guid reporterAccountId,
        Guid targetId,
        CancellationToken cancellationToken)
    {
        if (targetId == reporterAccountId)
        {
            return null;
        }

        var card = (await profiles.GetCardsAsync([targetId], cancellationToken)).GetValueOrDefault(targetId);
        if (card is null)
        {
            return null;
        }

        var isFriend = (await friends.GetAcceptedFriendIdsAsync(reporterAccountId, cancellationToken)).Contains(targetId);
        return ProfileDiscovery.IsVisibleTo(card.ProfileIsPublic, card.IsDiscoverable, false, isFriend)
            ? new ReportableContent(targetId, Describe(card.DisplayName, card.Biography, card.AvatarKey))
            : null;
    }

    public async Task<string?> DescribeCurrentAsync(Guid targetId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.UserProfiles.AsNoTracking()
            .Where(item => item.AccountId == targetId)
            .Select(item => new { item.DisplayName, item.Biography, item.AvatarKey })
            .SingleOrDefaultAsync(cancellationToken);
        return profile is null ? null : Describe(profile.DisplayName, profile.Biography, profile.AvatarKey);
    }

    public async Task<bool> HideAsync(Guid targetId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.UserProfiles.SingleOrDefaultAsync(item => item.AccountId == targetId, cancellationToken);
        if (profile is null)
        {
            return false;
        }

        profile.HideByModerator();
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static string Describe(string? displayName, string? biography, string? avatarKey) =>
        $"Nome: {displayName ?? "(sem nome)"}\nBiografia: {biography ?? "(vazia)"}\nAvatar: {avatarKey ?? "(iniciais)"}";
}
