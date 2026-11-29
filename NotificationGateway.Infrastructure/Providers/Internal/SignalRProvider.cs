using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>
/// Real-time push to connected browsers/apps through SignalR (group per tenant+user, so a message can never reach
/// another tenant's user). Fire-and-forget: SignalR cannot prove the client displayed it, so the status stays Sent.
/// </summary>
public sealed class SignalRProvider(IRealtimePublisher publisher, TimeProvider clock) : ProviderBase
{
    public const string Key = "signalr";
    public const string DisplayName = "SignalR real-time";

    /// <summary>Provider message id = this prefix + delivery id (SignalR has no message id of its own).</summary>
    public const string MessageIdPrefix = "signalr-";
    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.SignalR;
    public override ProviderDescriptor Descriptor { get; } = new(DisplayName, ProviderCapabilities.IdempotencyKey,
        Array.Empty<string>(), Array.Empty<string>());

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.RecipientUserId))
            return NotificationResult.RecipientRejected(ProviderMessages.NoUser, null, NotificationChannel.SignalR);

        try
        {
            await publisher.PublishToUserAsync(message.TenantId, message.RecipientUserId, new RealtimeMessage(message.DeliveryId,
                message.NotificationId, message.NotificationType, message.Priority.ToString(), message.Subject, message.Body, clock.GetUtcNow()), ct);
            return NotificationResult.Accepted(MessageIdPrefix + message.DeliveryId.ToString("N"));
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            return NotificationResult.Transient(ProviderErrorCodes.SignalRError, ex.Message);
        }
    }
}
