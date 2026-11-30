using Reelix.Api.Account.Contracts;
using Reelix.Api.Authentication;
using Reelix.Application.Authentication;

namespace Reelix.Api.Account.Handlers;

/// <summary>Handler of <c>POST /api/v1/account/deletion</c>: schedules the deletion; needs a sign-in from the last five minutes.</summary>
internal static class RequestAccountDeletionHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        RequestAccountDeletionUseCase useCase,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new RequestAccountDeletionCommand(subjectId, currentUser.IssuedAt),
            cancellationToken);
        return Results.Accepted(value: AccountDeletionResponse.From(result));
    }
}
