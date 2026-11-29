using Reelix.Application.Ratings;

namespace Reelix.Api.Ratings.Handlers;

/// <summary>Reads the <c>{targetType}</c> route value (name in any case or its number) of the Ratings routes.</summary>
internal static class RatingTargetTypes
{
    public static bool TryParse(string value, out RatingTargetType targetType) =>
        Enum.TryParse(value, ignoreCase: true, out targetType) && Enum.IsDefined(targetType);

    /// <summary>The fixed 400 of an unknown target type, answered by the handler on every route.</summary>
    public static IResult Invalid() =>
        Results.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Tipo de conteúdo inválido.",
            detail: "Use movie, series ou episode.");
}
