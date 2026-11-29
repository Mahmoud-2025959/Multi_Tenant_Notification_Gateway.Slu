using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Webhooks;

/// <summary>Provider specific callback parsing + signature verification. One per provider key that sends receipts.</summary>
public interface IProviderWebhookHandler
{
    string ProviderName { get; }
    bool Verify(WebhookRequest request, string signingSecret);
    IReadOnlyList<ProviderReceipt> Parse(WebhookRequest request);
}
