using Reelix.Api.Authentication;
using Reelix.Application.Authentication;

namespace Reelix.Api.Account.Handlers;

/// <summary>Handler of <c>POST /api/v1/account/deletion/cancel</c>: reactivates the account inside the grace period.</summary>
internal static class CancelAccountDeletionHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        CancelAccountDeletionUseCase useCase,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        await useCase.ExecuteAsync(new CancelAccountDeletionCommand(subjectId), cancellationToken);
        return Results.NoContent();
    }
}
