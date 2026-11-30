using Reelix.Application.Moderation;

namespace Reelix.Api.Moderation.Handlers;

/// <summary>Handler of <c>GET /api/v1/admin/reports/{id}</c>: a report with the content as reported and as it is now.</summary>
internal static class GetAdminReportHandler
{
    public static async Task<IResult> HandleAsync(
        GetReportUseCase useCase,
        Guid id,
        CancellationToken cancellationToken)
    {
        var detail = await useCase.ExecuteAsync(new GetReportQuery(id), cancellationToken);
        return detail is null ? Results.NotFound() : Results.Ok(detail.ToResponse());
    }
}
