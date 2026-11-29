using Reelix.Application.Authentication;

namespace Reelix.Application.Users;

/// <summary>
/// <c>GET /profile</c>: the caller's profile. It never writes: without an account or a profile the
/// answer is what a new profile holds (<see cref="UserProfileData.Empty"/>).
/// </summary>
public sealed class GetOwnProfileUseCase(
    IUserAccountRepository accounts,
    IUserProfileRepository profiles)
{
    public async Task<GetOwnProfileResult> ExecuteAsync(GetOwnProfileQuery query, CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(query.SubjectId, cancellationToken);
        var profile = account is null ? null : await profiles.FindAsync(account.Id, cancellationToken);
        return new GetOwnProfileResult(profile?.ToData() ?? UserProfileData.Empty);
    }
}
