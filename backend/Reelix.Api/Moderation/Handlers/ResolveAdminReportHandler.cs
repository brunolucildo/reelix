using Reelix.Api.Moderation.Contracts;
using Reelix.Application.Moderation;

namespace Reelix.Api.Moderation.Handlers;

/// <summary>Handler of <c>POST /api/v1/admin/reports/{id}/resolve</c>: hides the content or dismisses the report.</summary>
internal static class ResolveAdminReportHandler
{
    public static async Task<IResult> HandleAsync(
        ResolveReportUseCase useCase,
        Guid id,
        ResolveReportRequest request,
        CancellationToken cancellationToken)
    {
        var detail = await useCase.ExecuteAsync(new ResolveReportCommand(id, request.Action), cancellationToken);
        return detail is null ? Results.NotFound() : Results.Ok(detail.ToResponse());
    }
}
