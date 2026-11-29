using Reelix.Application.Errors;

namespace Reelix.Application.Catalog;

/// <summary>
/// A catalog provider failed or cannot serve the request. It carries a stable code (for example
/// <c>catalog_provider_rate_limited</c>), the kind of failure and an optional retry hint, never an
/// HTTP status: the TMDB/OMDb adapters create it and the Api maps the code to a status.
/// </summary>
public sealed class CatalogProviderException(
    string code,
    string message,
    ExternalDependencyFailure kind,
    TimeSpan? retryAfter = null) : ExternalDependencyError(code, message, kind, retryAfter);
