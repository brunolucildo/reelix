using System.Net;
using Microsoft.Extensions.Options;
using Reelix.Application.Errors;
using Reelix.Infrastructure.Authentication;

namespace Reelix.UnitTests.Account;

/// <summary>The Supabase admin call of spec 0027 (R11): the key goes only in the request and never in an error.</summary>
public sealed class SupabaseIdentityAccountRemoverTests
{
    private const string Key = "sb_secret_test_key_never_logged";

    private static readonly Guid UserId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private sealed class RecordingHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent($"body with {Key}") });
        }
    }

    private static SupabaseIdentityAccountRemover Remover(RecordingHandler handler, string? key = Key) =>
        new(
            new HttpClient(handler) { BaseAddress = new Uri("https://project.supabase.co/") },
            Options.Create(new SupabaseAdminOptions { ServiceRoleKey = key }));

    [Fact]
    public async Task Remove_CallsTheAdminEndpointWithTheKeyInTheHeadersOnly()
    {
        var handler = new RecordingHandler(HttpStatusCode.NoContent);

        await Remover(handler).RemoveAsync(UserId, CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal($"https://project.supabase.co/auth/v1/admin/users/{UserId}", request.RequestUri!.ToString());
        Assert.Equal(Key, request.Headers.GetValues("apikey").Single());
        Assert.Equal($"Bearer {Key}", request.Headers.Authorization!.ToString());
        Assert.DoesNotContain(Key, request.RequestUri.ToString());
    }

    [Fact]
    public async Task Remove_CountsAnAlreadyRemovedUserAsRemoved()
    {
        await Remover(new RecordingHandler(HttpStatusCode.NotFound)).RemoveAsync(UserId, CancellationToken.None);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Unauthorized)]
    public async Task Remove_FailsWithTheStatusOnly_NeverWithTheKeyOrTheBody(HttpStatusCode status)
    {
        var error = await Assert.ThrowsAsync<ExternalDependencyError>(() =>
            Remover(new RecordingHandler(status)).RemoveAsync(UserId, CancellationToken.None));

        Assert.Equal("supabase_user_removal_failed", error.Code);
        Assert.Contains(((int)status).ToString(), error.Message);
        Assert.DoesNotContain(Key, error.Message);
        Assert.DoesNotContain(UserId.ToString(), error.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task Remove_WithoutTheKeyConfigured_SendsNothing(string? key)
    {
        var handler = new RecordingHandler(HttpStatusCode.NoContent);

        await Assert.ThrowsAsync<ServiceUnavailableError>(() =>
            Remover(handler, key).RemoveAsync(UserId, CancellationToken.None));

        Assert.Empty(handler.Requests);
    }
}
