namespace Reelix.Application.Lists;

/// <summary>Whether each title is a favorite or in the watchlist of an account.</summary>
public interface ITitleRelationStatuses
{
    /// <summary>One status per requested id, in the requested order.</summary>
    Task<IReadOnlyList<TitleRelationStatus>> GetAsync(
        Guid accountId,
        IReadOnlyCollection<Guid> titleIds,
        CancellationToken cancellationToken);
}
