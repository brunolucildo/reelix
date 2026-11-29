using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Reelix.UnitTests.Characterization;

/// <summary>
/// Golden HTTP responses of the Batch 0 of specs 0015 and 0016 (one folder per spec): the status, the headers that are part of
/// the contract (<c>Retry-After</c>, <c>Location</c>) and the JSON body of a call, compared with a
/// file recorded from the code before the refactoring. Values that change per run (generated ids)
/// are replaced by named placeholders and the per-request <c>traceId</c> of a problem is dropped.
/// Set <c>REELIX_RECORD_GOLDEN=1</c> to (re)write the files; without it a missing file fails.
/// </summary>
internal static class GoldenResponse
{
    private static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static void AssertMatches(
        string name,
        HttpStatusCode status,
        string body,
        string? contentType,
        IReadOnlyDictionary<string, string> headers,
        IReadOnlyDictionary<Guid, string>? placeholders = null,
        IReadOnlyList<string>? providerCalls = null,
        string spec = "0015",
        [CallerFilePath] string callerPath = "")
    {
        var actual = Snapshot(status, body, contentType, headers, placeholders, providerCalls);
        var directory = Path.Combine(Path.GetDirectoryName(callerPath)!, "Golden", spec);
        var path = Path.Combine(directory, $"{name}.json");
        if (Environment.GetEnvironmentVariable("REELIX_RECORD_GOLDEN") == "1")
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(path, actual + Environment.NewLine);
            return;
        }

        Assert.True(File.Exists(path), $"Golden file {name}.json is missing; record it on the baseline code.");
        Assert.Equal(File.ReadAllText(path).Trim(), actual.Trim());
    }

    public static void AssertMatches(
        string name,
        ApiResult result,
        IReadOnlyDictionary<Guid, string>? placeholders = null,
        IReadOnlyList<string>? providerCalls = null,
        string spec = "0015",
        [CallerFilePath] string callerPath = "") =>
        AssertMatches(
            name,
            result.Status,
            result.Body,
            result.ContentType,
            result.Headers,
            placeholders,
            providerCalls,
            spec,
            callerPath);

    private static string Snapshot(
        HttpStatusCode status,
        string body,
        string? contentType,
        IReadOnlyDictionary<string, string> headers,
        IReadOnlyDictionary<Guid, string>? placeholders,
        IReadOnlyList<string>? providerCalls)
    {
        var text = body;
        foreach (var (id, placeholder) in placeholders ?? new Dictionary<Guid, string>())
        {
            text = text.Replace(id.ToString(), $"{{{placeholder}}}", StringComparison.OrdinalIgnoreCase);
        }

        JsonNode? parsedBody = null;
        if (!string.IsNullOrWhiteSpace(text))
        {
            parsedBody = JsonNode.Parse(text);
            if (parsedBody is JsonObject problem)
            {
                problem.Remove("traceId");
            }
        }

        var snapshot = new JsonObject
        {
            ["status"] = (int)status,
            ["contentType"] = contentType,
        };
        foreach (var header in new[] { "Retry-After", "Location" })
        {
            if (headers.TryGetValue(header, out var value))
            {
                foreach (var (id, placeholder) in placeholders ?? new Dictionary<Guid, string>())
                {
                    value = value.Replace(id.ToString(), $"{{{placeholder}}}", StringComparison.OrdinalIgnoreCase);
                }

                snapshot[header] = value;
            }
        }

        snapshot["body"] = parsedBody;
        if (providerCalls is not null)
        {
            snapshot["providerCalls"] = new JsonArray(
                providerCalls.Select(call => (JsonNode?)JsonValue.Create(call)).ToArray());
        }

        return snapshot.ToJsonString(Indented);
    }
}
