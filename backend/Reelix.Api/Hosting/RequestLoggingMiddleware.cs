using System.Diagnostics;

namespace Reelix.Api.Hosting;

/// <summary>
/// One structured access log per request (spec 0028, R10): method, route pattern, status and
/// duration, with the trace id from the logging scope. It never writes the query string, a body,
/// a header or the user: the route pattern (<c>/api/v1/lists/{id}</c>) stands in for the path.
/// </summary>
public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        finally
        {
            var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "unmatched";
            logger.LogInformation(
                "HTTP {Method} {Route} responded {StatusCode} in {ElapsedMs} ms (trace {TraceId})",
                context.Request.Method,
                route,
                context.Response.StatusCode,
                Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier);
        }
    }
}
