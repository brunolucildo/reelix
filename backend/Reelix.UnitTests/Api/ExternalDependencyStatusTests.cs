using Reelix.Api.Errors;
using Reelix.Application.Catalog;
using Reelix.Application.Errors;

namespace Reelix.UnitTests.Api;

/// <summary>The single code → status map of spec 0015 (R6).</summary>
public sealed class ExternalDependencyStatusTests
{
    [Theory]
    [InlineData("catalog_provider_timeout", ExternalDependencyFailure.Timeout, 504)]
    [InlineData("catalog_provider_unavailable", ExternalDependencyFailure.Unavailable, 503)]
    [InlineData("catalog_provider_rate_limited", ExternalDependencyFailure.RateLimited, 429)]
    [InlineData("catalog_provider_configuration_error", ExternalDependencyFailure.Unavailable, 503)]
    [InlineData("catalog_provider_not_configured", ExternalDependencyFailure.Unavailable, 503)]
    [InlineData("catalog_provider_bad_response", ExternalDependencyFailure.BadResponse, 502)]
    [InlineData("catalog_provider_invalid_response", ExternalDependencyFailure.BadResponse, 502)]
    [InlineData("catalog_title_not_found", ExternalDependencyFailure.NotFound, 404)]
    [InlineData("catalog_invalid_external_id", ExternalDependencyFailure.InvalidRequest, 400)]
    [InlineData("catalog_provider_not_supported", ExternalDependencyFailure.InvalidRequest, 400)]
    [InlineData("catalog_discovery_not_supported", ExternalDependencyFailure.InvalidRequest, 400)]
    public void EveryCatalogCode_HasItsStatus(string code, ExternalDependencyFailure kind, int status)
    {
        Assert.Equal(status, ExternalDependencyStatus.For(new CatalogProviderException(code, "x", kind)));
    }

    [Fact]
    public void TheCodeWins_OverTheKind()
    {
        var error = new CatalogProviderException(
            "catalog_provider_not_configured",
            "x",
            ExternalDependencyFailure.BadResponse);

        Assert.Equal(503, ExternalDependencyStatus.For(error));
    }

    [Theory]
    [InlineData(ExternalDependencyFailure.InvalidRequest, 400)]
    [InlineData(ExternalDependencyFailure.NotFound, 404)]
    [InlineData(ExternalDependencyFailure.RateLimited, 429)]
    [InlineData(ExternalDependencyFailure.Unavailable, 503)]
    [InlineData(ExternalDependencyFailure.Timeout, 504)]
    [InlineData(ExternalDependencyFailure.BadResponse, 502)]
    public void AnUnknownCode_FallsBackToTheKind(ExternalDependencyFailure kind, int status)
    {
        Assert.Equal(status, ExternalDependencyStatus.For(new CatalogProviderException("other_code", "x", kind)));
    }
}
