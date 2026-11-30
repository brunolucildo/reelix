namespace Reelix.Application.Errors;

/// <summary>
/// Base of the typed application errors (ADR 0012). A flow signals an expected failure by
/// throwing one of them; the Api maps it to an HTTP problem in a single place. The exception
/// <see cref="Exception.Message"/> is the user-facing detail (pt-BR); <see cref="Title"/> is the
/// optional user-facing summary when the error itself decides it.
/// </summary>
public abstract class ApplicationError : Exception
{
    protected ApplicationError(string message, string? title = null, Exception? innerException = null)
        : base(message, innerException)
    {
        Title = title;
    }

    /// <summary>The summary shown to the user, or null to let the route decide.</summary>
    public string? Title { get; }
}

/// <summary>The request is well formed but breaks a rule (HTTP 400).</summary>
public class ValidationError(string message, string? title = null, Exception? innerException = null)
    : ApplicationError(message, title, innerException);

/// <summary>The resource does not exist or is not visible to the caller (HTTP 404).</summary>
public class NotFoundError(string message, string? title = null, Exception? innerException = null)
    : ApplicationError(message, title, innerException);

/// <summary>The request conflicts with the current state of the resource (HTTP 409).</summary>
public class ConflictError(string message, string? title = null, Exception? innerException = null)
    : ApplicationError(message, title, innerException);

/// <summary>A capability is turned off or not configured (HTTP 503).</summary>
public class ServiceUnavailableError(string message, string? title = null, Exception? innerException = null)
    : ApplicationError(message, title, innerException);

/// <summary>The caller is not authenticated (HTTP 401).</summary>
public class UnauthenticatedError(string message = "Autenticação necessária.", Exception? innerException = null)
    : ApplicationError(message, null, innerException);

/// <summary>The caller must confirm the password again before this sensitive action (HTTP 401, <c>recent_login_required</c>).</summary>
public class RecentLoginRequiredError(string message = "Confirme sua senha de novo para continuar.")
    : ApplicationError(message, "Confirme sua senha");

/// <summary>The account is deactivated by a pending deletion (HTTP 403, <c>account_pending_deletion</c>).</summary>
public class AccountDeactivatedError(string message = "Sua conta está em exclusão. Cancele a exclusão para voltar a usar o Reelix.")
    : ApplicationError(message, "Conta em exclusão");

/// <summary>
/// What went wrong with an external dependency, independent of any transport. The Api turns it
/// (and the stable <see cref="ExternalDependencyError.Code"/>) into an HTTP status in one place.
/// </summary>
public enum ExternalDependencyFailure
{
    /// <summary>The request to the dependency was invalid (an unsupported provider or identifier).</summary>
    InvalidRequest,

    /// <summary>The dependency says the requested item does not exist.</summary>
    NotFound,

    /// <summary>The dependency limited the calls; <see cref="ExternalDependencyError.RetryAfter"/> may carry a hint.</summary>
    RateLimited,

    /// <summary>The dependency is down, unreachable or not configured on the server.</summary>
    Unavailable,

    /// <summary>The dependency took too long to answer.</summary>
    Timeout,

    /// <summary>The dependency answered with something unexpected or invalid.</summary>
    BadResponse,
}

/// <summary>
/// An external dependency (a catalog provider, for example) failed. Carries a stable
/// <see cref="Code"/>, the <see cref="Kind"/> of failure and an optional <see cref="RetryAfter"/>
/// hint. It knows nothing about HTTP: the adapters create it and the Api decides the status.
/// </summary>
public class ExternalDependencyError(
    string code,
    string message,
    ExternalDependencyFailure kind,
    TimeSpan? retryAfter = null,
    Exception? innerException = null) : ApplicationError(message, null, innerException)
{
    public string Code { get; } = code;

    public ExternalDependencyFailure Kind { get; } = kind;

    public TimeSpan? RetryAfter { get; } = retryAfter;
}
