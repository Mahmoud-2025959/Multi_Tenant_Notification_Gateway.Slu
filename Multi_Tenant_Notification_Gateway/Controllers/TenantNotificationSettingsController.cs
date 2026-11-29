using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Auth;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Settings;
using NotificationGateway.Application.Webhooks;
using NotificationGateway.Domain.Enums;

namespace Multi_Tenant_Notification_Gateway.Controllers;

/// <summary>
/// Tenant notification settings (spec §5.C). {tenantId} accepts the tenant code ("tenant-001") or its GUID and is
/// validated against the token by TenantResolutionMiddleware: a tenant admin can only reach their own tenant.
/// </summary>
[ApiController]
[Route("api/tenants/{tenantId}")]
[Authorize(Policy = Policies.TenantAdmin)]
public sealed class TenantNotificationSettingsController(
    TenantNotificationSettingsService settings,
    ChannelSettingsService channels,
    ProviderConfigurationService providers,
    RoutingRuleService routing,
    QuotaSettingsService quotas,
    WebhookService webhooks) : ControllerBase
{
    // ------------------------------------------------------------ overall settings

    /// <summary>Policies, every channel with its provider chain, and quotas with current consumption.</summary>
    [HttpGet("notification-settings")]
    public Task<NotificationSettingsDto> GetSettings(CancellationToken ct) => settings.GetAsync(ct);

    [HttpPut("notification-settings")]
    public Task<NotificationSettingsDto> UpdateSettings(UpdateNotificationSettingsRequest request, CancellationToken ct) => settings.UpdateAsync(request, ct);

    // ------------------------------------------------------------ channels (activation, retry policy, provider chain)

    /// <summary>?search=&amp;isEnabled=&amp;isConfigured=&amp;page=&amp;pageSize=&amp;sortBy=channel|isEnabled|maxAttempts</summary>
    [HttpGet("channels")]
    public Task<PagedResult<ChannelSettingDto>> Channels([FromQuery] ChannelListQuery query, CancellationToken ct) => channels.ListAsync(query, ct);

    [HttpPut("channels/{channelId}")]
    public Task<ChannelSettingDto> UpdateChannel(NotificationChannel channelId, UpdateChannelSettingRequest request, CancellationToken ct) =>
        channels.UpsertAsync(channelId, request, ct);

    /// <summary>Ordered chain: [0] = primary provider, [1..] = fallbacks.</summary>
    [HttpGet("channels/{channelId}/providers")]
    public Task<IReadOnlyList<ProviderChainItemDto>> GetChain(NotificationChannel channelId, CancellationToken ct) => providers.GetChainAsync(channelId, ct);

    [HttpPut("channels/{channelId}/providers")]
    public Task<IReadOnlyList<ProviderChainItemDto>> SetChain(NotificationChannel channelId, SetProviderChainRequest request, CancellationToken ct) =>
        providers.SetChainAsync(channelId, request, ct);

    // ------------------------------------------------------------ provider configurations (secrets are write-only)

    /// <summary>
    /// ?search=(name/provider key/sender)&amp;channel=&amp;providerKey=&amp;isActive=&amp;isShared=
    /// &amp;page=&amp;pageSize=&amp;sortBy=channel|name|providerKey|createdAt|updatedAt
    /// </summary>
    [HttpGet("providers")]
    public Task<PagedResult<ProviderConfigurationDto>> Providers([FromQuery] ProviderConfigurationQuery query, CancellationToken ct) =>
        providers.ListAsync(query, ct);

    [HttpGet("providers/{providerId:guid}")]
    public Task<ProviderConfigurationDto> GetProvider(Guid providerId, CancellationToken ct) => providers.GetAsync(providerId, ct);

    [HttpPost("providers")]
    public async Task<ActionResult<ProviderConfigurationDto>> CreateProvider(string tenantId, CreateProviderConfigurationRequest request, CancellationToken ct)
    {
        var created = await providers.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetProvider), new { tenantId, providerId = created.Id }, created);
    }

    [HttpPut("providers/{providerId:guid}")]
    public Task<ProviderConfigurationDto> UpdateProvider(Guid providerId, UpdateProviderConfigurationRequest request, CancellationToken ct) =>
        providers.UpdateAsync(providerId, request, ct);

    /// <summary>Secret rotation: new envelope, SecretVersion + 1. Values are never returned.</summary>
    [HttpPut("providers/{providerId:guid}/secrets")]
    public Task<ProviderConfigurationDto> RotateSecrets(Guid providerId, RotateSecretsRequest request, CancellationToken ct) =>
        providers.RotateSecretsAsync(providerId, request, ct);

    [HttpDelete("providers/{providerId:guid}")]
    public async Task<IActionResult> DeleteProvider(Guid providerId, CancellationToken ct)
    {
        await providers.DeactivateAsync(providerId, ct);
        return NoContent();
    }

    // ------------------------------------------------------------ routing rules

    /// <summary>?search=(name/type)&amp;isActive=&amp;notificationType=&amp;minPriority=&amp;page=&amp;pageSize=&amp;sortBy=order|name</summary>
    [HttpGet("routing-rules")]
    public Task<PagedResult<RoutingRuleDto>> RoutingRules([FromQuery] RoutingRuleListQuery query, CancellationToken ct) => routing.ListAsync(query, ct);

    [HttpPost("routing-rules")]
    public Task<RoutingRuleDto> CreateRule(UpsertRoutingRuleRequest request, CancellationToken ct) => routing.CreateAsync(request, ct);

    [HttpPut("routing-rules/{ruleId:guid}")]
    public Task<RoutingRuleDto> UpdateRule(Guid ruleId, UpsertRoutingRuleRequest request, CancellationToken ct) => routing.UpdateAsync(ruleId, request, ct);

    [HttpDelete("routing-rules/{ruleId:guid}")]
    public async Task<IActionResult> DeleteRule(Guid ruleId, CancellationToken ct) { await routing.DeleteAsync(ruleId, ct); return NoContent(); }

    // ------------------------------------------------------------ quotas (read: tenant admin, write: platform)

    /// <summary>
    /// Live usage per quota: used, remaining, usage %, period end. ?channel=&amp;period=&amp;minUsagePercent=&amp;search=
    /// &amp;page=&amp;pageSize=&amp;sortBy=channel|period|limit|used|usagePercent|remaining
    /// </summary>
    [HttpGet("quotas")]
    public Task<PagedResult<QuotaDto>> Quotas([FromQuery] QuotaListQuery query, CancellationToken ct) => quotas.ListAsync(query, ct);

    [HttpGet("quotas/{quotaId:guid}")]
    public Task<QuotaDto> GetQuota(Guid quotaId, CancellationToken ct) => quotas.GetAsync(quotaId, ct);

    /// <summary>Creates the quota for (channel, period) or replaces its limit.</summary>
    [HttpPut("quotas")]
    [Authorize(Policy = Policies.SystemAdmin)]
    public Task<QuotaDto> UpsertQuota(UpsertQuotaRequest request, CancellationToken ct) => quotas.UpsertAsync(request, ct);

    /// <summary>
    /// Change an existing quota: { "limit": 5000 } sets a new limit, { "adjustBy": 500 } raises it, { "adjustBy": -200 } lowers it.
    /// Takes effect on the next send. Lowering below what was already used blocks further sends until the period ends.
    /// </summary>
    [HttpPatch("quotas/{quotaId:guid}")]
    [Authorize(Policy = Policies.SystemAdmin)]
    public Task<QuotaDto> AdjustQuota(Guid quotaId, AdjustQuotaRequest request, CancellationToken ct) => quotas.AdjustAsync(quotaId, request, ct);

    /// <summary>Starts the current period's usage again from zero (e.g. extra volume was purchased).</summary>
    [HttpPost("quotas/{quotaId:guid}/reset-usage")]
    [Authorize(Policy = Policies.SystemAdmin)]
    public Task<QuotaDto> ResetQuotaUsage(Guid quotaId, CancellationToken ct) => quotas.ResetUsageAsync(quotaId, ct);

    [HttpDelete("quotas/{quotaId:guid}")]
    [Authorize(Policy = Policies.SystemAdmin)]
    public async Task<IActionResult> DeleteQuota(Guid quotaId, CancellationToken ct) { await quotas.DeleteAsync(quotaId, ct); return NoContent(); }

    // ------------------------------------------------------------ provider callback (webhook) registrations

    /// <summary>?search=(provider key)&amp;isActive=&amp;providerConfigurationId=&amp;page=&amp;pageSize=&amp;sortBy=createdAt|providerKey|isActive</summary>
    [HttpGet("webhooks")]
    public Task<PagedResult<WebhookRegistrationDto>> Webhooks([FromQuery] WebhookListQuery query, CancellationToken ct) => webhooks.ListAsync(query, ct);

    /// <summary>The signing secret is returned ONCE in this response.</summary>
    [HttpPost("webhooks")]
    public Task<WebhookSecretDto> CreateWebhook(CreateWebhookRequest request, CancellationToken ct) => webhooks.CreateAsync(request, ct);

    [HttpPost("webhooks/{webhookId:guid}/rotate-secret")]
    public Task<WebhookSecretDto> RotateWebhookSecret(Guid webhookId, RotateWebhookSecretRequest request, CancellationToken ct) =>
        webhooks.RotateSecretAsync(webhookId, request, ct);

    [HttpDelete("webhooks/{webhookId:guid}")]
    public async Task<IActionResult> DeleteWebhook(Guid webhookId, CancellationToken ct) { await webhooks.DeactivateAsync(webhookId, ct); return NoContent(); }
}
