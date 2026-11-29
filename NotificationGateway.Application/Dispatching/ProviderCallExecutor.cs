using NotificationGateway.Domain.Common;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Notifications;
using NotificationGateway.Domain.Providers;

namespace NotificationGateway.Application.Dispatching;

/// <summary>
/// Decrypts the configuration's secrets for this call only, builds the provider-neutral message and enforces the
/// channel timeout. Classification of the outcome:
/// <list type="bullet">
/// <item>secrets unreadable: nothing was sent, ProviderFailure (safe to fail over)</item>
/// <item>our timeout fired: the request may already be at the provider, Uncertain</item>
/// <item>adapter threw: unknown state, Uncertain</item>
/// </list>
/// </summary>
public sealed class ProviderCallExecutor(ISecretProtector protector, ILogger<ProviderCallExecutor> logger) : IProviderCallExecutor
{
    public async Task<NotificationResult> ExecuteAsync(INotificationProvider adapter, NotificationDelivery delivery,
        TenantProviderConfiguration configuration, int timeoutSeconds, CancellationToken cancellationToken)
    {
        if (!TryBuildContext(configuration, out var context))
            return NotificationResult.ProviderFailure(AppMessages.Reasons.SecretsUnreadable.Code, AppMessages.Reasons.SecretsUnreadable.Format());

        var message = new NotificationMessage(delivery.TenantId, delivery.NotificationId, delivery.Id, delivery.ProviderIdempotencyKey,
            delivery.Channel, delivery.Notification.NotificationType, delivery.Priority, delivery.Recipient?.UserId, delivery.Address,
            delivery.Subject, delivery.Body ?? string.Empty, context);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
        var stopwatch = Stopwatch.StartNew();
        try
        {
            return await adapter.SendAsync(message, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return NotificationResult.Uncertain(AppMessages.Reasons.ProviderTimeout.Code,
                AppMessages.Reasons.ProviderTimeout.Format(adapter.ProviderName, timeoutSeconds, stopwatch.ElapsedMilliseconds));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Adapter {Provider} threw unexpectedly", adapter.ProviderName);
            return NotificationResult.Uncertain(AppMessages.Reasons.AdapterException.Code, AppMessages.Reasons.AdapterException.Format(ex.GetType().Name, ex.Message));
        }
    }

    private bool TryBuildContext(TenantProviderConfiguration configuration, out ProviderConfigurationContext context)
    {
        try
        {
            var secretsJson = protector.Unprotect(configuration.EncryptedSecrets, SecretBindings.ProviderConfig(configuration.Id));
            context = new ProviderConfigurationContext(configuration.Id, configuration.TenantId,
                JsonDocument.Parse(string.IsNullOrWhiteSpace(configuration.SettingsJson) ? DomainDefaults.EmptyJsonObject : configuration.SettingsJson).RootElement,
                JsonSerializer.Deserialize<Dictionary<string, string>>(secretsJson) ?? new(),
                configuration.SenderIdentity);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not decrypt configuration {ConfigurationId}", configuration.Id);
            context = null!;
            return false;
        }
    }
}
