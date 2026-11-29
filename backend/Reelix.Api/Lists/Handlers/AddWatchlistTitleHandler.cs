using Reelix.Api.Authentication;
using Reelix.Api.Lists.Contracts;
using Reelix.Application.Lists;

namespace Reelix.Api.Lists.Handlers;

/// <summary>Handler of <c>PUT /api/v1/watchlist/{titleId}</c>.</summary>
internal static class AddWatchlistTitleHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        AddWatchlistTitleUseCase useCase,
        Guid titleId,
        TitleMutationRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new AddWatchlistTitleCommand(subjectId, titleId, request.ContentType),
            cancellationToken);
        return Results.Ok(new MutationResult(result.Added));
    }
}
