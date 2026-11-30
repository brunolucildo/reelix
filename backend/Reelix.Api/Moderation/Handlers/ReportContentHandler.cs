using Reelix.Api.Authentication;
using Reelix.Api.Moderation.Contracts;
using Reelix.Application.Moderation;

namespace Reelix.Api.Moderation.Handlers;

/// <summary>Handler of <c>POST /api/v1/reports</c>: reports a piece of another person's content.</summary>
internal static class ReportContentHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        ReportContentUseCase useCase,
        CreateReportRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var result = await useCase.ExecuteAsync(
            new ReportContentCommand(subjectId, request.TargetType, request.TargetId, request.Reason, request.Details),
            cancellationToken);
        return result is not { ReportId: { } reportId, OwnerAccountId: { } ownerAccountId }
            ? Results.NotFound()
            : result.Created
                ? Results.Created($"/api/v1/reports/{reportId}", new ReportCreatedResponse(reportId, ownerAccountId))
                : Results.Ok(new ReportCreatedResponse(reportId, ownerAccountId));
    }
}
