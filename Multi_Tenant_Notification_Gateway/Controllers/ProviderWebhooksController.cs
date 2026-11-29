using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Multi_Tenant_Notification_Gateway.Localization;
using Multi_Tenant_Notification_Gateway.Middleware;
using NotificationGateway.Application.Webhooks;

namespace Multi_Tenant_Notification_Gateway.Controllers;

/// <summary>
/// Public provider callbacks. No JWT: ownership comes from the unguessable token in the URL and the signature is
/// verified with that webhook's secret before anything is applied. Rate limited per caller IP.
/// </summary>
[ApiController]
[Route("api/webhooks")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitSetup.WebhookPolicy)]
public sealed class ProviderWebhooksController(WebhookService service, IConfiguration configuration, IApiMessageLocalizer messages) : ControllerBase
{
    /// <summary>Signatures are computed over the exact bytes: invalid UTF-8 is rejected instead of being "repaired".</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private const int MaxBodyBytes = 1_048_576;

    /// <summary>Provider subscription handshake (e.g. Meta WhatsApp "hub.challenge").</summary>
    [HttpGet("{providerKey}/{token}")]
    public async Task<IActionResult> Verify(string providerKey, string token,
        [FromQuery(Name = "hub.mode")] string? mode, [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        [FromQuery(Name = "hub.challenge")] string? challenge, CancellationToken ct)
    {
        var echo = await service.VerifySubscriptionAsync(providerKey, token, mode, verifyToken, challenge, ct);
        return echo is null ? NotFound() : Content(echo, "text/plain");
    }

    [HttpPost("{providerKey}/{token}")]
    [RequestSizeLimit(MaxBodyBytes)]
    public async Task<IActionResult> Receive(string providerKey, string token, CancellationToken ct)
    {
        // 1) Read the raw body ONCE (bounded by RequestSizeLimit) and keep it re-readable for the form parser.
        Request.EnableBuffering(bufferThreshold: 64 * 1024, bufferLimit: MaxBodyBytes);
        byte[] raw;
        using (var buffer = new MemoryStream())
        {
            await Request.Body.CopyToAsync(buffer, ct);
            raw = buffer.ToArray();
        }
        Request.Body.Position = 0;

        string body;
        try { body = StrictUtf8.GetString(raw); }
        catch (DecoderFallbackException) { return BadRequest(new ProblemDetails { Status = 400, Title = messages.Title("Body is not valid UTF-8") }); }

        // 2) Form fields (Twilio posts application/x-www-form-urlencoded and signs URL + sorted fields).
        var form = new Dictionary<string, string>(StringComparer.Ordinal);
        if (Request.HasFormContentType && raw.Length > 0)
        {
            var parsed = await Request.ReadFormAsync(ct);
            foreach (var kv in parsed) form[kv.Key] = kv.Value.ToString();
            Request.Body.Position = 0;
        }

        var headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        var result = await service.HandleAsync(providerKey, token, new WebhookRequest(PublicUrl(), headers, body, form), ct);
        return Ok(result);
    }

    /// <summary>
    /// The URL the PROVIDER called (Twilio signs it). Behind a reverse proxy the local scheme/host differ from the public
    /// ones, so Webhooks:PublicBaseUrl (e.g. https://notify.example.gov.eg) wins when configured; otherwise the
    /// forwarded headers from trusted proxies (UseForwardedHeaders) are used.
    /// </summary>
    private string PublicUrl()
    {
        var publicBase = configuration["Webhooks:PublicBaseUrl"];
        var pathAndQuery = $"{Request.PathBase}{Request.Path}{Request.QueryString}";
        return string.IsNullOrWhiteSpace(publicBase)
            ? $"{Request.Scheme}://{Request.Host}{pathAndQuery}"
            : publicBase.TrimEnd('/') + pathAndQuery;
    }
}
