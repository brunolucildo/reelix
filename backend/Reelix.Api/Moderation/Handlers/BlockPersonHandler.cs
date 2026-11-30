using Reelix.Api.Authentication;
using Reelix.Application.Moderation;

namespace Reelix.Api.Moderation.Handlers;

/// <summary>Handler of <c>PUT /api/v1/blocks/{accountId}</c>: blocks another account.</summary>
internal static class BlockPersonHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        BlockPersonUseCase useCase,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(new BlockPersonCommand(subjectId, accountId), cancellationToken);
        return result.Blocked ? Results.NoContent() : Results.NotFound();
    }
}
