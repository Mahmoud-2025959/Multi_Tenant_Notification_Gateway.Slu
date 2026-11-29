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
[Route(WebhookRoutes.Base)]
[AllowAnonymous]
[EnableRateLimiting(RateLimitSetup.WebhookPolicy)]
public sealed class ProviderWebhooksController(WebhookService service, IConfiguration configuration) : ControllerBase
{
    /// <summary>Signatures are computed over the exact bytes: invalid UTF-8 is rejected instead of being "repaired".</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private const int MaxBodyBytes = 1_048_576;
    private const int BufferThresholdBytes = 64 * 1024;

    /// <summary>Configuration key of the public base URL providers call (needed behind a reverse proxy).</summary>
    public const string PublicBaseUrlKey = "Webhooks:PublicBaseUrl";

    /// <summary>Query parameters of Meta's subscription handshake.</summary>
    public static class MetaHandshake
    {
        public const string Mode = "hub.mode";
        public const string VerifyToken = "hub.verify_token";
        public const string Challenge = "hub.challenge";
    }

    /// <summary>Provider subscription handshake (e.g. Meta WhatsApp "hub.challenge").</summary>
    [HttpGet("{providerKey}/{token}")]
    public async Task<IActionResult> Verify(string providerKey, string token,
        [FromQuery(Name = MetaHandshake.Mode)] string? mode, [FromQuery(Name = MetaHandshake.VerifyToken)] string? verifyToken,
        [FromQuery(Name = MetaHandshake.Challenge)] string? challenge, CancellationToken ct)
    {
        var echo = await service.VerifySubscriptionAsync(providerKey, token, mode, verifyToken, challenge, ct);
        return echo is null ? NotFound() : Content(echo, System.Net.Mime.MediaTypeNames.Text.Plain);
    }

    [HttpPost("{providerKey}/{token}")]
    [RequestSizeLimit(MaxBodyBytes)]
    public async Task<IActionResult> Receive(string providerKey, string token, CancellationToken ct)
    {
        // 1) Read the raw body ONCE (bounded by RequestSizeLimit) and keep it re-readable for the form parser.
        Request.EnableBuffering(bufferThreshold: BufferThresholdBytes, bufferLimit: MaxBodyBytes);
        byte[] raw;
        using (var buffer = new MemoryStream())
        {
            await Request.Body.CopyToAsync(buffer, ct);
            raw = buffer.ToArray();
        }
        Request.Body.Position = 0;

        string body;
        try { body = StrictUtf8.GetString(raw); }
        catch (DecoderFallbackException)
        {
            return BadRequest(ProblemResponses.Create(HttpContext, StatusCodes.Status400BadRequest, ApiMessages.Titles.InvalidUtf8, ProblemCodes.InvalidBody, null));
        }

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
        var publicBase = configuration[PublicBaseUrlKey];
        var pathAndQuery = $"{Request.PathBase}{Request.Path}{Request.QueryString}";
        return string.IsNullOrWhiteSpace(publicBase)
            ? Request.Scheme + Uri.SchemeDelimiter + Request.Host + pathAndQuery
            : publicBase.TrimEnd('/') + pathAndQuery;
    }
}
