using Reelix.Application.Authentication;

namespace Reelix.Application.Ratings;

/// <summary><c>DELETE /ratings/{type}/{id}</c>: removes the caller's rating of the target, if any.</summary>
public sealed class DeleteRatingUseCase(
    IUserAccountRepository accounts,
    IRatingStore ratings)
{
    public async Task<DeleteRatingResult> ExecuteAsync(
        DeleteRatingCommand command,
        CancellationToken cancellationToken)
    {
        if (command.TargetId == Guid.Empty || !Enum.IsDefined(command.TargetType))
        {
            throw new ArgumentException("Informe um título válido.", nameof(command.TargetId));
        }

        var account = await accounts.EnsureAsync(command.SubjectId, cancellationToken);
        await ratings.DeleteAsync(account.Id, command.TargetId, command.TargetType.ToDomain(), cancellationToken);
        return new DeleteRatingResult();
    }
}
