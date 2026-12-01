using Reelix.Api.Authentication;
using Reelix.Api.Moderation.Contracts;
using Reelix.Application.Moderation;

namespace Reelix.Api.Moderation.Handlers;

/// <summary>Handler of <c>GET /api/v1/blocks</c>: one page of the people the caller blocked.</summary>
internal static class GetBlockedPeopleHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetBlockedPeopleUseCase useCase,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var people = await useCase.ExecuteAsync(new GetBlockedPeopleQuery(subjectId, page, pageSize), cancellationToken);
        return Results.Ok(new BlockedPeoplePageResponse(
            people.Items
                .Select(person => new BlockedPersonResponse(person.AccountId, person.DisplayName, person.AvatarKey, person.BlockedAt))
                .ToArray(),
            people.Page,
            people.PageSize,
            people.TotalCount));
    }
}
