using System.Security.Cryptography;
using System.Text;

namespace Reelix.Api.Moderation;

/// <summary>
/// The key of the owner for the administrative routes (spec 0030, R11): the <c>X-Admin-Key</c> header
/// against the server setting <c>Admin:ApiKey</c>. Both sides are hashed before the comparison so its
/// time does not depend on how much of the key matches. No key, a wrong key or a key that is not
/// configured answer 401 without a body that says which; the key is never read from the query string
/// and never logged.
/// </summary>
public sealed class AdminApiKeyFilter(IConfiguration configuration) : IEndpointFilter
{
    public const string HeaderName = "X-Admin-Key";

    public const string SettingName = "Admin:ApiKey";

    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var expected = configuration[SettingName];
        var provided = context.HttpContext.Request.Headers[HeaderName].ToString();
        if (string.IsNullOrWhiteSpace(expected) || string.IsNullOrEmpty(provided) || !Matches(provided, expected))
        {
            return ValueTask.FromResult<object?>(Results.StatusCode(StatusCodes.Status401Unauthorized));
        }

        return next(context);
    }

    private static bool Matches(string provided, string expected) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(provided)),
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
}
