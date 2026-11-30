using Reelix.Api.Authentication;
using Reelix.Application.Moderation;

namespace Reelix.Api.Moderation.Handlers;

/// <summary>Handler of <c>DELETE /api/v1/blocks/{accountId}</c>: lifts the caller's block.</summary>
internal static class UnblockPersonHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        UnblockPersonUseCase useCase,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        await useCase.ExecuteAsync(new UnblockPersonCommand(subjectId, accountId), cancellationToken);
        return Results.NoContent();
    }
}
