using Reelix.Api.Moderation.Contracts;
using Reelix.Application.Moderation;

namespace Reelix.Api.Moderation.Handlers;

/// <summary>Handler of <c>GET /api/v1/admin/reports</c>: the reports by state, oldest first.</summary>
internal static class ListAdminReportsHandler
{
    public static async Task<IResult> HandleAsync(
        ListReportsUseCase useCase,
        string? status,
        int? page,
        int? pageSize,
        CancellationToken cancellationToken)
    {
        var listing = await useCase.ExecuteAsync(
            new ListReportsQuery(status, page ?? 1, pageSize ?? 50),
            cancellationToken);
        return Results.Ok(new AdminReportsPageResponse(
            listing.Items.Select(item => item.ToResponse()).ToArray(),
            listing.Page,
            listing.PageSize,
            listing.TotalCount));
    }
}
