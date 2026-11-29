namespace Reelix.Application.Social;

/// <summary>Port exposed by Social to the other modules: who are an account's accepted friends.</summary>
public interface IFriendDirectory
{
    Task<IReadOnlyList<Guid>> GetAcceptedFriendIdsAsync(
        Guid accountId,
        CancellationToken cancellationToken);
}
