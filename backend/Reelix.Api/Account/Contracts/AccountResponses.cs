using Reelix.Application.Authentication;

namespace Reelix.Api.Account.Contracts;

/// <summary>
/// HTTP contract of <c>GET /api/v1/account/export</c>: <c>exportedAt</c>, <c>account</c> and one
/// section per module at the root of the JSON, with the module's data under its own key.
/// </summary>
public static class AccountExportResponse
{
    public static IReadOnlyDictionary<string, object> From(ExportAccountDataResult export)
    {
        var response = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["exportedAt"] = export.ExportedAt,
            ["account"] = new
            {
                export.Account.Id,
                export.Account.Email,
                export.Account.CreatedAt,
                export.Account.DeletionScheduledFor,
            },
        };
        foreach (var (section, data) in export.Sections)
        {
            response[section] = data;
        }

        return response;
    }

    /// <summary>The download name, dated in UTC: <c>reelix-meus-dados-2026-11-30.json</c>.</summary>
    public static string FileName(DateTimeOffset exportedAt) =>
        $"reelix-meus-dados-{exportedAt.UtcDateTime:yyyy-MM-dd}.json";
}

/// <summary>HTTP contract of <c>POST /api/v1/account/deletion</c>.</summary>
public sealed record AccountDeletionResponse(DateTimeOffset ScheduledFor)
{
    public static AccountDeletionResponse From(RequestAccountDeletionResult result) => new(result.ScheduledFor);
}
