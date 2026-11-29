using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Reelix.Infrastructure;

/// <summary>
/// The address of an external provider (TMDB, OMDb, Expo, OpenAI). It defaults to the real one and
/// may point elsewhere only in Development or Testing, so a provider token can never be sent to an
/// arbitrary host in production (spec 0021, R12).
/// </summary>
internal static class ProviderBaseUrl
{
    public const string TestingEnvironment = "Testing";

    public static OptionsBuilder<TOptions> ValidateBaseUrl<TOptions>(
        this OptionsBuilder<TOptions> builder,
        Func<TOptions, string> baseUrl,
        string defaultUrl,
        string key)
        where TOptions : class =>
        builder.Validate<IHostEnvironment>(
            (options, environment) => IsAllowed(baseUrl(options), defaultUrl, environment),
            $"{key} must be an absolute HTTP(S) URL; only Development and Testing may change it from {defaultUrl}.");

    public static bool IsAllowed(string? baseUrl, string defaultUrl, IHostEnvironment environment)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return false;
        }

        return uri == new Uri(defaultUrl) ||
            environment.IsDevelopment() ||
            environment.IsEnvironment(TestingEnvironment);
    }
}
