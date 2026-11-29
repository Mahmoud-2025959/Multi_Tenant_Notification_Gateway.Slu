using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using NotificationGateway.Application.Providers;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>Twilio Messages API shared by Twilio SMS and Twilio WhatsApp (same endpoint, auth, errors and receipts).</summary>
internal static class TwilioMessaging
{
    public const string HttpClientName = "twilio";

    private static readonly HashSet<string> RecipientErrors = new() { "21211", "21614", "21610", "21408", "63003", "63024" };

    public static async Task<NotificationResult> SendAsync(IHttpClientFactory factory, ProviderConfigurationContext cfg,
        Dictionary<string, string> form, CancellationToken ct)
    {
        var sid = cfg.Secret("accountSid");
        if (cfg.Setting("statusCallbackUrl") is { } callback) form["StatusCallback"] = callback;

        var baseUrl = cfg.Setting("baseUrl") ?? "https://api.twilio.com";
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl.TrimEnd('/')}/2010-04-01/Accounts/{sid}/Messages.json")
        {
            Content = new FormUrlEncodedContent(form)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.ASCII.GetBytes($"{sid}:{cfg.Secret("authToken")}")));

        var (response, body, failure) = await ProviderHttp.SendAsync(factory, HttpClientName, request, ct);
        if (failure is not null) return failure;

        if (response!.IsSuccessStatusCode)
            return NotificationResult.Accepted(ProviderHttp.JsonString(body, "sid"), (int)response.StatusCode);

        var code = ProviderHttp.JsonString(body, "code");
        if ((int)response.StatusCode == 400 && code is not null && RecipientErrors.Contains(code))
            return NotificationResult.RecipientRejected($"twilio_{code}", ProviderHttp.JsonString(body, "message") ?? body, 400);
        return ProviderBase.Classify(response.StatusCode, body, badRequestMeansRecipient: false);
    }
}
