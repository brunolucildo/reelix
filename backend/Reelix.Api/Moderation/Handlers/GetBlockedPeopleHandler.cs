using Reelix.Api.Authentication;
using Reelix.Api.Moderation.Contracts;
using Reelix.Application.Moderation;

namespace Reelix.Api.Moderation.Handlers;

/// <summary>Handler of <c>GET /api/v1/blocks</c>: the people the caller blocked.</summary>
internal static class GetBlockedPeopleHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetBlockedPeopleUseCase useCase,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var people = await useCase.ExecuteAsync(new GetBlockedPeopleQuery(subjectId), cancellationToken);
        return Results.Ok(people
            .Select(person => new BlockedPersonResponse(person.AccountId, person.DisplayName, person.AvatarKey, person.BlockedAt))
            .ToArray());
    }
}
