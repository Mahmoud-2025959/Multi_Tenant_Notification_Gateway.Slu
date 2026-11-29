using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using NotificationGateway.Application.Providers;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>Shared HTTP plumbing for JSON/form provider APIs: one place for the "did the request leave us?" rules.</summary>
internal static class ProviderHttp
{
    public static async Task<(HttpResponseMessage? Response, string Body, NotificationResult? Failure)> SendAsync(
        IHttpClientFactory factory, string clientName, HttpRequestMessage request, CancellationToken ct)
    {
        try
        {
            var response = await factory.CreateClient(clientName).SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            return (response, body, null);
        }
        catch (OperationCanceledException) { throw; }   // the dispatcher turns its own timeout into Uncertain
        catch (HttpRequestException ex) when (ex.InnerException is SocketException)
        {
            return (null, string.Empty, NotificationResult.Transient(ProviderErrorCodes.ConnectFailed, ex.Message));   // never reached the provider
        }
        catch (HttpRequestException ex)
        {
            return (null, string.Empty, NotificationResult.Uncertain(ProviderErrorCodes.ConnectionLost, ex.Message));    // may have reached it
        }
    }

    public static string? JsonString(string body, params string[] path)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var e = doc.RootElement;
            foreach (var p in path)
            {
                if (int.TryParse(p, out var i))
                {
                    if (e.ValueKind != JsonValueKind.Array || e.GetArrayLength() <= i) return null;
                    e = e[i];
                }
                else if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(p, out e)) return null;
            }
            return e.ValueKind == JsonValueKind.String ? e.GetString() : e.ValueKind is JsonValueKind.Number ? e.GetRawText() : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>
    /// Convention for template-based channels (WhatsApp business templates): each non-empty line of the rendered gateway
    /// template body is one positional parameter ({{1}}, {{2}}, ...) of the provider-approved template.
    /// </summary>
    public static string[] Lines(string body) =>
        body.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public static bool LooksArabic(string text) => text.Any(c => c is >= '؀' and <= 'ۿ');

    public static string? StringSetting(JsonElement settings, string name) =>
        settings.ValueKind == JsonValueKind.Object && settings.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
