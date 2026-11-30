using Reelix.Api.Account.Contracts;
using Reelix.Api.Authentication;
using Reelix.Application.Authentication;

namespace Reelix.Api.Account.Handlers;

/// <summary>Handler of <c>GET /api/v1/account/export</c>: the JSON file with everything Reelix keeps about the caller.</summary>
internal static class ExportAccountDataHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        HttpResponse response,
        ExportAccountDataUseCase useCase,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var export = await useCase.ExecuteAsync(new ExportAccountDataQuery(subjectId, currentUser.Email), cancellationToken);
        response.Headers.CacheControl = "no-store";
        response.Headers.ContentDisposition = $"attachment; filename=\"{AccountExportResponse.FileName(export.ExportedAt)}\"";
        return Results.Ok(AccountExportResponse.From(export));
    }
}
