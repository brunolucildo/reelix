using System.Net;
using System.Text;

namespace Reelix.UnitTests.Characterization;

/// <summary>
/// Stand-in for the TMDB and OMDb HTTP APIs (spec 0015, Batch 0): the real adapters run against
/// it, so the tests pin the whole chain from the provider response to the HTTP problem. A test
/// registers a responder per path prefix; the first matching prefix wins. Every request is kept
/// so a test can prove the order and the parameters of the calls did not change.
/// </summary>
public sealed class FakeCatalogHttp : HttpMessageHandler
{
    private readonly object _gate = new();
    private readonly List<(string Prefix, Func<HttpRequestMessage, HttpResponseMessage> Respond)> _routes = [];
    private readonly List<string> _requests = [];

    public IReadOnlyList<string> Requests
    {
        get
        {
            lock (_gate)
            {
                return _requests.ToArray();
            }
        }
    }

    public void Reset()
    {
        lock (_gate)
        {
            _routes.Clear();
            _requests.Clear();
        }
    }

    /// <summary>Answers requests whose host and path start with <paramref name="prefix"/> (e.g. <c>api.themoviedb.org/3/tv/77</c>).</summary>
    public void On(string prefix, Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        lock (_gate)
        {
            _routes.Add((prefix, respond));
        }
    }

    public void OnJson(string prefix, string json, HttpStatusCode status = HttpStatusCode.OK) =>
        On(prefix, _ => Json(json, status));

    public static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var target = request.RequestUri!.Host + request.RequestUri.PathAndQuery;
        Func<HttpRequestMessage, HttpResponseMessage>? respond;
        lock (_gate)
        {
            _requests.Add(target);
            respond = _routes
                .Where(route => target.StartsWith(route.Prefix, StringComparison.Ordinal))
                .Select(route => route.Respond)
                .FirstOrDefault();
        }

        return Task.FromResult(respond?.Invoke(request) ?? new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
