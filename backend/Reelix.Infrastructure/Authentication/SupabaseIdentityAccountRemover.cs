using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using Reelix.Application.Authentication;
using Reelix.Application.Errors;

namespace Reelix.Infrastructure.Authentication;

/// <summary>Removes the user through <c>DELETE /auth/v1/admin/users/{id}</c>; a user that is already gone counts as removed.</summary>
public sealed class SupabaseIdentityAccountRemover(HttpClient client, IOptions<SupabaseAdminOptions> options)
    : IIdentityAccountRemover
{
    public async Task RemoveAsync(Guid supabaseUserId, CancellationToken cancellationToken)
    {
        var key = options.Value.ServiceRoleKey;
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ServiceUnavailableError("A remoção da identidade não está configurada no servidor.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Delete, $"auth/v1/admin/users/{supabaseUserId}");
        request.Headers.Add("apikey", key);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        using var response = await client.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.NotFound)
        {
            return;
        }

        // The status only: the body and the request never reach the message (they carry the key and ids).
        throw new ExternalDependencyError(
            "supabase_user_removal_failed",
            $"O Supabase recusou a remoção da identidade (HTTP {(int)response.StatusCode}).",
            ExternalDependencyFailure.Unavailable);
    }
}
