using Reelix.Api.Authentication;
using Reelix.Api.Tracking.Contracts;
using Reelix.Application.Tracking;

namespace Reelix.Api.Tracking.Handlers;

/// <summary>Handler of <c>GET /api/v1/tracking/history</c>.</summary>
internal static class GetWatchHistoryHandler
{
    public static async Task<IResult> HandleAsync(
        ICurrentUser currentUser,
        GetWatchHistoryUseCase useCase,
        int page = 1,
        int pageSize = 20,
        string? type = null,
        string sort = "newest",
        CancellationToken cancellationToken = default)
    {
        if (currentUser.SubjectId is not { } subjectId)
        {
            return Results.Unauthorized();
        }

        var itemType = TrackingRouteParameters.ItemType(type);
        var order = TrackingRouteParameters.Order(sort);
        var result = await useCase.ExecuteAsync(
            new GetWatchHistoryQuery(subjectId, itemType, page, pageSize, order),
            cancellationToken);
        return Results.Ok(TrackingPageResponse<TrackingHistoryEntryResponse>.From(
            result.History,
            TrackingHistoryEntryResponse.From));
    }
}
