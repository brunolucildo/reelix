using Reelix.Application.Errors;

namespace Reelix.Api.Errors;

/// <summary>
/// The single translation from an external dependency failure to an HTTP status (spec 0015, R6).
/// The stable codes of the catalog adapters are mapped one by one; any other code falls back to
/// the <see cref="ExternalDependencyError.Kind"/> of the failure.
/// </summary>
public static class ExternalDependencyStatus
{
    private static readonly IReadOnlyDictionary<string, int> ByCode = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["catalog_provider_timeout"] = StatusCodes.Status504GatewayTimeout,
        ["catalog_provider_unavailable"] = StatusCodes.Status503ServiceUnavailable,
        ["catalog_provider_rate_limited"] = StatusCodes.Status429TooManyRequests,
        ["catalog_provider_configuration_error"] = StatusCodes.Status503ServiceUnavailable,
        ["catalog_provider_not_configured"] = StatusCodes.Status503ServiceUnavailable,
        ["catalog_provider_bad_response"] = StatusCodes.Status502BadGateway,
        ["catalog_provider_invalid_response"] = StatusCodes.Status502BadGateway,
        ["catalog_title_not_found"] = StatusCodes.Status404NotFound,
        ["catalog_invalid_external_id"] = StatusCodes.Status400BadRequest,
        ["catalog_provider_not_supported"] = StatusCodes.Status400BadRequest,
        ["catalog_discovery_not_supported"] = StatusCodes.Status400BadRequest,
    };

    public static int For(ExternalDependencyError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return ByCode.TryGetValue(error.Code, out var status) ? status : ForKind(error.Kind);
    }

    public static int ForKind(ExternalDependencyFailure kind) => kind switch
    {
        ExternalDependencyFailure.InvalidRequest => StatusCodes.Status400BadRequest,
        ExternalDependencyFailure.NotFound => StatusCodes.Status404NotFound,
        ExternalDependencyFailure.RateLimited => StatusCodes.Status429TooManyRequests,
        ExternalDependencyFailure.Timeout => StatusCodes.Status504GatewayTimeout,
        ExternalDependencyFailure.BadResponse => StatusCodes.Status502BadGateway,
        _ => StatusCodes.Status503ServiceUnavailable,
    };
}
